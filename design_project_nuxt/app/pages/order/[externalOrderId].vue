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

function statusTone(status?: string): "completed" | "picking" | "open" {
  const s = status?.toLowerCase() ?? ""
  if (s === "completed") return "completed"
  if (s === "picking" || s === "in progress" || s === "pending") return "picking"
  return "open"
}

function statusIcon(status?: string): "check" | "picking" | "open" {
  const tone = statusTone(status)
  if (tone === "completed") return "check"
  if (tone === "picking") return "picking"
  return "open"
}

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
      body: { picker_id: userId.value }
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
  <section class="overview-page">
    <div class="overview-content">
      <div v-if="showOrderDetails">
        <h1>Order {{ externalOrderId }}</h1>

        <p v-if="pending" class="loading">Loading...</p>
        <p v-else-if="error" class="error">Failed to load order items.</p>

        <div v-else class="details-wrap">
          <div class="summary-grid">
            <span class="label">Order date:</span>  <span>{{ order?.order_date }}</span>
            <span class="label">Client:</span>       <span>{{ order?.customer }}</span>
            <span class="label">Service:</span>      <span>{{ order?.service }}</span>
            <span class="label">Status:</span>       <span>{{ order?.status }}</span>
            <span class="label">Priority:</span>     <span>{{ order?.priority }}</span>
            <span class="label">Picker:</span>       <span>{{ order?.picker_name || "Unassigned" }}</span>
            <span class="label">Quantity:</span>     <span>{{ totalQuantity }}</span>
          </div>

          <div v-if="canSelfAssign" class="assign-wrap">
            <button
                class="assign-btn"
                type="button"
                :disabled="assigningToSelf"
                @click="assignToSelf"
            >
              {{ assigningToSelf ? "Assigning..." : "Assign to me" }}
            </button>
            <p v-if="assignError" class="error">{{ assignError }}</p>
          </div>

          <div class="table-wrap">
            <table>
              <thead>
              <tr>
                <th>Item name</th>
                <th>Item ID</th>
                <th>Quantity</th>
                <th>Status</th>
              </tr>
              </thead>
              <tbody>
              <tr
                  v-for="item in items"
                  :key="`${externalOrderId}-${item.item_id}`"
                  class="clickable-row"
                  @click="goToItem(item.item_id)"
              >
                <td>{{ item.item_name }}</td>
                <td>{{ item.item_id }}</td>
                <td class="numeric">{{ item.quantity }}</td>
                <td>
                  <UiPillBadge
                      :label="item.status"
                      :tone="statusTone(item.status)"
                      :icon="statusIcon(item.status)"
                  />
                </td>
              </tr>
              </tbody>
            </table>
          </div>

          <button class="refresh-btn" @click="refresh">Refresh</button>
        </div>
      </div>

      <NuxtPage />
    </div>
  </section>
</template>

<style scoped>
.overview-page {
  min-height: 100vh;
  padding: 48px 56px;
  box-sizing: border-box;
  background: #f6f6f6;
  font-family: Arial, Helvetica, sans-serif;
}

.overview-content {
  width: 100%;
  max-width: 1100px;
}

h1 {
  margin: 0 0 32px;
  color: #f58627;
  font-size: 56px;
  line-height: 1.1;
  font-weight: 800;
  letter-spacing: -0.02em;
}

.loading,
.error {
  margin: 24px 0;
  font-size: 18px;
}

.error {
  color: #ff2a22;
}

.details-wrap {
  display: flex;
  flex-direction: column;
  gap: 20px;
}

.summary-grid {
  display: grid;
  grid-template-columns: auto 1fr;
  gap: 16px 24px;
  font-size: 15px;
  font-weight: 600;
}

.label {
  color: #000000;
  font-weight: 100;
}

.assign-wrap {
  display: flex;
  align-items: center;
  gap: 16px;
}

.assign-btn {
  border: none;
  border-radius: 999px;
  background: #f58627;
  color: #ffffff;
  font-size: 14px;
  font-weight: 700;
  padding: 10px 18px;
  cursor: pointer;
}

.assign-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.assign-btn:not(:disabled):hover {
  filter: brightness(0.96);
}

.table-wrap {
  width: 100%;
  overflow-x: auto;
  padding-bottom: 8px;
}

table {
  width: 100%;
  min-width: 680px;
  border-collapse: collapse;
  color: #0f0f0f;
}

thead th {
  height: 44px;
  padding: 0 14px;
  border-bottom: 1px solid #b4b4b4;
  text-align: center;
  font-size: 13px;
  color: #666666;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

tbody td {
  height: 56px;
  padding: 0 14px;
  border-bottom: 1px solid #b4b4b4;
  text-align: center;
  font-size: 14px;
  font-weight: 500;
}

tbody tr {
  transition: background 0.15s ease;
}

.clickable-row {
  cursor: pointer;
}

.clickable-row:hover {
  background: #fafafa;
}

.numeric {
  font-weight: 100;
}

.refresh-btn {
  align-self: flex-start;
  border: none;
  border-radius: 999px;
  background: #f58627;
  color: #ffffff;
  font-size: 14px;
  font-weight: 700;
  padding: 10px 18px;
  cursor: pointer;
}

.refresh-btn:hover {
  filter: brightness(0.96);
}

@media (max-width: 1500px) {
  h1 {
    font-size: 46px;
  }

  tbody td {
    font-size: 13px;
  }
}

@media (max-width: 1100px) {
  .overview-page {
    padding: 40px 24px;
  }

  h1 {
    font-size: 36px;
    margin-bottom: 24px;
  }

  .summary-grid {
    grid-template-columns: 1fr;
  }

  tbody td {
    font-size: 12px;
    padding: 0 10px;
  }
}
</style>