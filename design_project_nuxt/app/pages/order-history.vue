<script setup lang="ts">
definePageMeta({ middleware: ["auth"] })

type OrderStatus = "Picked" | "InProgress" | "Canceled" | "Assigned" | "Delivering" | "Delivered"
type OrderPriority = "High" | "Medium" | "Low"

interface OrderFromApi {
  external_order_id: string
  service: string
  order_date: string
  customer: string
  status: OrderStatus
  priority: OrderPriority
  picker_id: string | null
  picker_name: string | null
  items: { item_id: string; item_name: string; quantity: number; status: string }[]
}

const STATUS_FILTER_OPTIONS: Array<{ value: OrderStatus | "All"; label: string }> = [
  { value: "All", label: "All statuses" },
  { value: "Picked", label: "Picked" },
  { value: "Assigned", label: "Assigned" },
  { value: "Delivering", label: "Delivering" },
  { value: "Delivered", label: "Delivered" },
  { value: "Canceled", label: "Canceled" }
]

const config = useRuntimeConfig()
const apiBase = import.meta.server ? config.apiBaseInternal : config.public.apiBase
const { authHeaders } = useAuthSession()
const authHeaderValue = computed(() => authHeaders.value)

const { data, pending, error } = await useFetch<{ orders: OrderFromApi[] }>(`${apiBase}/api/order`, {
  headers: authHeaderValue,
  watch: [authHeaderValue],
  server: false
})

const allRows = computed(() => data.value?.orders ?? [])
const historyRows = computed(() =>
  allRows.value.filter((row) => row.status !== "InProgress")
)

const searchQuery = ref("")
const statusFilter = ref<OrderStatus | "All">("All")
const showFilters = ref(false)

const filteredRows = computed(() => {
  const q = searchQuery.value.toLowerCase().trim()

  let base = historyRows.value
  if (statusFilter.value !== "All") {
    base = base.filter((r) => r.status === statusFilter.value)
  }

  if (!q) return base

  return base.filter((r) =>
    r.external_order_id.toLowerCase().includes(q)
    || (r.picker_name ?? "").toLowerCase().includes(q)
    || r.customer.toLowerCase().includes(q)
  )
})

const orderUrl = (externalOrderId: string) => `/order/${encodeURIComponent(externalOrderId)}`

function handleRowClick(id: string) {
  navigateTo(orderUrl(id))
}

function toggleFilters() {
  showFilters.value = !showFilters.value
}
</script>

<template>
  <section class="history-page">
    <div class="history-content">
      <h1>Order history</h1>

      <OverviewOrdersToolbar v-model="searchQuery" @filter="toggleFilters" />

      <div v-if="showFilters" class="history-filters">
        <label class="status-filter">
          <span>Status</span>
          <select v-model="statusFilter">
            <option
              v-for="option in STATUS_FILTER_OPTIONS"
              :key="option.value"
              :value="option.value"
            >
              {{ option.label }}
            </option>
          </select>
        </label>
      </div>

      <p v-if="pending" class="loading">Loading...</p>
      <p v-else-if="error" class="error">Failed to load orders.</p>

      <div v-else class="table-wrap">
        <table>
          <OverviewOrdersTableHeader />
          <tbody>
            <tr
              v-for="row in filteredRows"
              :key="row.external_order_id"
              class="clickable-row"
              @click="handleRowClick(row.external_order_id)"
            >
              <td data-label="Order ID">{{ row.external_order_id }}</td>
              <td data-label="Priority">{{ row.priority }}</td>
              <td data-label="Order status">{{ row.status }}</td>
              <td data-label="Assigned picker" class="picker">{{ row.picker_name || "Unassigned" }}</td>
              <td data-label="Number of items" class="numeric">{{ row.items?.length ?? 0 }}</td>
              <td data-label="Items with issue" class="numeric">0</td>
              <td data-label="Notes" class="notes">
                <span class="service-tag">{{ row.service }}</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </section>
</template>

<style scoped>
.history-page {
  min-height: 100vh;
  padding: 48px 56px;
  box-sizing: border-box;
  background: #f6f6f6;
  font-family: Arial, Helvetica, sans-serif;
}

.history-content {
  width: 100%;
  max-width: 1160px;
}

h1 {
  margin: 0;
  margin-bottom: 24px;
  color: #27426b;
  font-size: 40px;
  line-height: 1.1;
  font-weight: 800;
  letter-spacing: -0.02em;
}

.history-filters {
  margin-bottom: 16px;
  display: flex;
  align-items: center;
  gap: 16px;
} 

.status-filter {
  display: flex;
  flex-direction: column;
  font-size: 12px;
  color: #555;
}

.status-filter select {
  margin-top: 4px;
  min-height: 32px;
  border-radius: 8px;
  border: 1px solid #d2dae7;
  padding: 0 10px;
  font-size: 13px;
  background: #fff;
}

.loading,
.error {
  margin: 24px 0;
  font-size: 18px;
}

.error {
  color: #ff2a22;
}

.table-wrap {
  width: 100%;
  overflow-x: auto;
  padding-bottom: 8px;
  -webkit-overflow-scrolling: touch;
}

table {
  width: 100%;
  min-width: 980px;
  border-collapse: collapse;
  color: #0f0f0f;
}

tbody td {
  height: 56px;
  padding: 0 14px;
  border-bottom: 1px solid #b4b4b4;
  text-align: center;
  font-size: 14px;
  font-weight: 500;
}

.picker {
  font-weight: 600;
}

.numeric {
  font-weight: 600;
}

.notes {
  text-align: left;
  padding-left: 24px;
}

.service-tag {
  display: inline-flex;
  min-height: 24px;
  align-items: center;
  border-radius: 999px;
  background: #edf2f9;
  padding: 0 10px;
  font-size: 12px;
  color: #27426b;
  text-transform: capitalize;
}

.clickable-row {
  cursor: pointer;
}

@media (max-width: 1500px) {
  h1 {
    font-size: 32px;
  }

  tbody td {
    font-size: 13px;
  }
}

@media (max-width: 1100px) {
  .history-page {
    padding: 40px 24px;
  }

  h1 {
    font-size: 28px;
  }

  tbody td {
    font-size: 12px;
    padding: 0 10px;
  }

  .notes {
    padding-left: 12px;
  }
}

@media (max-width: 900px) {
  .history-page {
    padding: 28px 16px;
  }

  h1 {
    font-size: 26px;
  }

  .history-filters {
    flex-direction: column;
    align-items: stretch;
  }

  .status-filter select {
    width: 100%;
  }

  table {
    min-width: 0;
  }

  thead {
    display: none;
  }

  table,
  tbody,
  tr,
  td {
    display: block;
    width: 100%;
  }

  tbody tr {
    margin-bottom: 14px;
    background: #fff;
    border-radius: 14px;
    box-shadow: 0 10px 20px rgba(19, 32, 64, 0.08);
  }

  tbody td {
    height: auto;
    padding: 12px 14px;
    text-align: left;
    border-bottom: 1px solid #eef1f7;
  }

  tbody td:last-child {
    border-bottom: 0;
  }

  tbody td::before {
    content: attr(data-label);
    display: block;
    font-size: 11px;
    letter-spacing: 0.04em;
    text-transform: uppercase;
    color: #7b88a3;
    margin-bottom: 6px;
    font-weight: 700;
  }
}

@media (max-width: 640px) {
  .history-page {
    padding: 22px 12px;
  }

  tbody td {
    font-size: 13px;
    padding: 10px 12px;
  }

  table {
    min-width: 0;
  }
}
</style>

