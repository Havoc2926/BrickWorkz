<script setup lang="ts">
definePageMeta({ middleware: ["auth"] })

interface OrderItemFromApi {
  item_id: string
  item_name: string
  quantity: number
  status: string
}

interface OrderFromApi {
  external_order_id: string
  service: string
  order_date: string
  customer: string
  status: string
  priority: string
  picker_id: string | null
  picker_name: string | null
  items: OrderItemFromApi[]
}

const route = useRoute()
const config = useRuntimeConfig()
const apiBase = process.server ? config.apiBaseInternal : config.public.apiBase
const { role, userId, authHeaders, token } = useAuthSession()
const authHeaderValue = computed(() => authHeaders.value)

const externalOrderId = computed(() => String(route.params.externalOrderId ?? ""))
const showOrderDetails = computed(() => !route.params.itemId)
const assigningToSelf = ref(false)
const assignError = ref("")

const { data, pending, error, refresh } = await useFetch<OrderFromApi>(
  () => `${apiBase}/api/order/${encodeURIComponent(externalOrderId.value)}`,
  {
    headers: authHeaderValue,
    watch: [externalOrderId, authHeaderValue],
    server: false
  }
)

const order = computed(() => data.value ?? null)
const items = computed(() => data.value?.items ?? [])
const totalQuantity = computed(() =>
  items.value.reduce((sum: number, item: { quantity?: number }) => sum + (item.quantity ?? 0), 0)
)

const canSelfAssign = computed(() => {
  const roleValue = role.value?.toLowerCase()
  return roleValue === "picker" && !order.value?.picker_id && Boolean(userId.value)
})

function itemUrl(itemId: string) {
  return `/order/${encodeURIComponent(externalOrderId.value)}/item/${encodeURIComponent(itemId)}`
}

function goToItem(itemId: string) {
  navigateTo(itemUrl(itemId))
}

async function assignToSelf() {
  if (!canSelfAssign.value || !userId.value || !token.value) return

  assigningToSelf.value = true
  assignError.value = ""

  try {
    await $fetch(`${apiBase}/api/order/${encodeURIComponent(externalOrderId.value)}`, {
      method: "PATCH",
      headers: authHeaders.value,
      body: {
        picker_id: userId.value
      }
    })

    await refresh()
  } catch (err: any) {
    assignError.value = err?.data?.error ?? "Failed to assign this order."
  } finally {
    assigningToSelf.value = false
  }
}
</script>

<template>
  <div>
    <section v-if="showOrderDetails">
      <h1>Order {{ externalOrderId }}</h1>

      <p v-if="pending">Loading...</p>
      <p v-else-if="error">Failed to load order items.</p>

      <div v-else>
        <p>Order date: {{ order?.order_date }}</p>
        <p>Client: {{ order?.customer }}</p>
        <p>Service: {{ order?.service }}</p>
        <p>Status: {{ order?.status }}</p>
        <p>Priority: {{ order?.priority }}</p>
        <p>Assigned picker: {{ order?.picker_name || "Unassigned" }}</p>
        <p>Quantity: {{ totalQuantity }}</p>

        <button
          v-if="canSelfAssign"
          type="button"
          :disabled="assigningToSelf"
          @click="assignToSelf"
        >
          {{ assigningToSelf ? "Assigning..." : "Assign to me" }}
        </button>
        <p v-if="assignError">{{ assignError }}</p>

        <ul>
          <li
            v-for="item in items"
            :key="`${externalOrderId}-${item.item_id}`"
            class="clickable-item"
            @click="goToItem(item.item_id)"
          >
            {{ item.item_name }} ({{ item.item_id }}) x{{ item.quantity }} - {{ item.status }}
          </li>
        </ul>
      </div>

      <button @click="refresh">Refresh</button>
    </section>

    <NuxtPage />
  </div>
</template>
