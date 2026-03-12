<script setup lang="ts">
definePageMeta({ middleware: ["auth"] })

interface OrderItemFromApi {
  item_id: string
  item_name: string
  color_name: string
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

interface OrderListItemFromApi {
  external_order_id: string
}

interface OrdersResponseFromApi {
  orders: OrderListItemFromApi[]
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

const { data: ordersData } = await useFetch<OrdersResponseFromApi>(
  `${apiBase}/api/order`,
  {
    headers: authHeaderValue,
    watch: [authHeaderValue],
    server: false
  }
)

const order = computed(() => data.value ?? null)
const items = computed(() => data.value?.items ?? [])
const orderList = computed(() => ordersData.value?.orders ?? [])
const currentOrderIndex = computed(() =>
  orderList.value.findIndex((row) => row.external_order_id === externalOrderId.value)
)
const previousOrderId = computed(() =>
  currentOrderIndex.value > 0 ? orderList.value[currentOrderIndex.value - 1]?.external_order_id ?? null : null
)
const nextOrderId = computed(() =>
  currentOrderIndex.value >= 0 && currentOrderIndex.value < orderList.value.length - 1
    ? orderList.value[currentOrderIndex.value + 1]?.external_order_id ?? null
    : null
)
const totalQuantity = computed(() =>
    items.value.reduce((sum: number, item: { quantity?: number }) => sum + (item.quantity ?? 0), 0)
)

const canSelfAssign = computed(() => {
  const roleValue = role.value?.toLowerCase()
  return roleValue === "picker" && !order.value?.picker_id && Boolean(userId.value)
})

const formattedOrderDate = computed(() => {
  if (!order.value?.order_date) return "—"
  const d = new Date(order.value.order_date)
  const date = d.toLocaleDateString("en-GB")          // dd/mm/yyyy
  const time = d.toLocaleTimeString("en-GB", { hour: "2-digit", minute: "2-digit" }) // hh:mm
  return `${date}, ${time}`
})

const STATUS_OPTIONS: Array<{ value: string; label: string }> = [
  { value: "Picked",     label: "Picked"      },
  { value: "InProgress", label: "In progress" },
  { value: "Canceled",   label: "Canceled"    },
  { value: "Assigned",   label: "Assigned"    },
  { value: "Delivering", label: "Delivering"  },
  { value: "Delivered",  label: "Delivered"   }
]

const patchingStatus = ref(false)
const patchStatusError = ref("")

async function onStatusChanged(event: Event) {
  const value = (event.target as HTMLSelectElement).value
  patchingStatus.value = true
  patchStatusError.value = ""
  try {
    await $fetch(`${apiBase}/api/order/${encodeURIComponent(externalOrderId.value)}`, {
      method: "PATCH",
      headers: authHeaders.value,
      body: { status: value }
    })
    await refresh()
  } catch (err: any) {
    patchStatusError.value = err?.data?.error ?? "Failed to update status."
  } finally {
    patchingStatus.value = false
  }
}

function itemUrl(itemId: string) {
  return `/order/${encodeURIComponent(externalOrderId.value)}/item/${encodeURIComponent(itemId)}`
}

function goToItem(itemId: string) {
  navigateTo(itemUrl(itemId))
}

function goBackToOverview() {
  navigateTo("/overview")
}

function goToSiblingOrder(targetOrderId: string | null) {
  if (!targetOrderId) return
  navigateTo(`/order/${encodeURIComponent(targetOrderId)}`)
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
            <span class="label">Order date:</span>  <span>{{ formattedOrderDate }}</span>
            <span class="label">Client:</span>       <span>{{ order?.customer }}</span>
            <span class="label">Service:</span>      <span>{{ order?.service }}</span>
            <span class="label">Priority:</span>     <span>{{ order?.priority }}</span>
            <span class="label">Picker:</span>       <span>{{ order?.picker_name || "Unassigned" }}</span>
            <span class="label">Quantity:</span>     <span>{{ totalQuantity }}</span>
            <span class="label">Status:</span>
            <span>
              <select
                  class="table-select summary-select"
                  :value="order?.status"
                  :disabled="patchingStatus"
                  @change="onStatusChanged($event)"
              >
                <option v-for="option in STATUS_OPTIONS" :key="option.value" :value="option.value">
                  {{ option.label }}
                </option>
              </select>
              <span v-if="patchStatusError" class="error">{{ patchStatusError }}</span>
            </span>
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
              <tbody>
              <tr
                  v-for="item in items"
                  :key="`${externalOrderId}-${item.item_id}`"
                  class="clickable-row"
                  @click="goToItem(item.item_id)"
              >
                <td>{{ item.item_name }}</td>
                <td>{{ item.color_name }}</td>
                <td class="numeric">{{ item.quantity }} pcs.</td>
              </tr>
              </tbody>
            </table>
          </div>

          <button class="refresh-btn" @click="refresh">Refresh</button>

          <div class="order-nav">
            <button
              class="nav-link"
              type="button"
              :disabled="!previousOrderId"
              @click="goToSiblingOrder(previousOrderId)"
            >
              <span class="nav-arrow">←</span>
              <span>Previous</span>
            </button>

            <button class="order-pill" type="button" @click="goBackToOverview">
              <span class="order-pill-icon">✪</span>
              <span>Back to overview</span>
            </button>

            <button
              class="nav-link nav-link-right"
              type="button"
              :disabled="!nextOrderId"
              @click="goToSiblingOrder(nextOrderId)"
            >
              <span>Next</span>
              <span class="nav-arrow">→</span>
            </button>
          </div>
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
  -webkit-overflow-scrolling: touch;
}

table {
  width: 100%;
  min-width: 680px;
  border-collapse: separate;
  border-spacing: 0 14px;
  color: #0f0f0f;
}

thead th {
  height: 44px;
  padding: 0 14px;
  border-bottom: 1px solid #d0d0d0;
  text-align: center;
  font-size: 13px;
  color: #666666;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

tbody td {
  height: 64px;
  padding: 0 18px;
  border-top: 1px solid #d0d0d0;
  border-bottom: 1px solid #d0d0d0;
  background: #f6f6f6;
  text-align: left;
  font-size: 14px;
  font-weight: 500;
}

tbody td:first-child {
  border-left: 1px solid #d0d0d0;
  border-top-left-radius: 6px;
  border-bottom-left-radius: 6px;
}

tbody td:last-child {
  border-right: 1px solid #d0d0d0;
  border-top-right-radius: 6px;
  border-bottom-right-radius: 6px;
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
  text-align: right;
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

.order-nav {
  display: grid;
  grid-template-columns: 1fr auto 1fr;
  align-items: center;
  gap: 16px;
  padding-top: 8px;
}

.nav-link {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  border: none;
  background: transparent;
  padding: 0;
  color: #222222;
  font-size: 18px;
  font-weight: 500;
  cursor: pointer;
}

.nav-link-right {
  justify-self: end;
}

.nav-link:disabled {
  opacity: 0.35;
  cursor: not-allowed;
}

.nav-arrow {
  font-size: 28px;
  line-height: 1;
}

.order-pill {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 10px;
  min-height: 50px;
  border: 1px solid #cabfd2;
  border-radius: 999px;
  background: transparent;
  padding: 0 24px;
  color: #4a4650;
  font-size: 17px;
  font-weight: 500;
  cursor: pointer;
}

.order-pill-icon {
  font-size: 18px;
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

  .order-nav {
    grid-template-columns: 1fr;
  }

  .nav-link,
  .nav-link-right {
    justify-self: start;
  }
}

@media (max-width: 900px) {
  .overview-page {
    padding: 28px 16px;
  }

  h1 {
    font-size: 32px;
  }

  .summary-grid {
    gap: 12px;
  }

  .assign-wrap {
    flex-direction: column;
    align-items: flex-start;
  }

  table {
    min-width: 600px;
  }
}

@media (max-width: 640px) {
  .overview-page {
    padding: 22px 12px;
  }

  h1 {
    font-size: 26px;
  }

  tbody td {
    font-size: 12px;
    padding: 0 10px;
  }

  .order-nav {
    gap: 10px;
  }

  .order-pill {
    width: 100%;
    justify-content: center;
  }
}

.table-select {
  min-height: 34px;
  min-width: 120px;
  border: 1px solid #d2dae7;
  border-radius: 8px;
  background: #fff;
  padding: 0 10px;
  font-size: 15px;
  font-weight: 600;
}

.table-select:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.summary-select {
  margin-top: -4px;
}

</style>
