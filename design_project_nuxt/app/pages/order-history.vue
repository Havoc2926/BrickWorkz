<script setup lang="ts">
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

const { data, pending, error } = await useFetch<{ orders: OrderFromApi[] }>(`${apiBase}/api/order`)

const allRows = computed(() => data.value?.orders ?? [])
const historyRows = computed(() =>
  allRows.value.filter((row) => row.status !== "InProgress")
)

const searchQuery = ref("")
const statusFilter = ref<OrderStatus | "All">("All")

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
</script>

<template>
  <section class="history-page">
    <div class="history-content">
      <div class="history-header">
        <h1>Order history</h1>
        <div class="filters">
          <OverviewOrdersToolbar v-model="searchQuery" />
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
              <td>{{ row.external_order_id }}</td>
              <td>{{ row.priority }}</td>
              <td>{{ row.status }}</td>
              <td class="picker">{{ row.picker_name || "Unassigned" }}</td>
              <td class="numeric">{{ row.items?.length ?? 0 }}</td>
              <td class="numeric">0</td>
              <td class="notes">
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

.history-header {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 24px;
}

.history-header h1 {
  margin: 0;
  color: #27426b;
  font-size: 40px;
  line-height: 1.1;
  font-weight: 800;
  letter-spacing: -0.02em;
}

.filters {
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
  .history-header h1 {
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

  .history-header {
    flex-direction: column;
    align-items: flex-start;
  }

  .filters {
    width: 100%;
    justify-content: space-between;
    flex-wrap: wrap;
  }

  .history-header h1 {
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
</style>

