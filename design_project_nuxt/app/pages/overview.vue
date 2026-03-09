<script setup lang="ts">
const config = useRuntimeConfig()
const apiBase = import.meta.server ? config.apiBaseInternal : config.public.apiBase

const { data, pending, error, refresh } = await useFetch<{ orders: OrderFromApi[] }>(
    `${apiBase}/api/order`
)
const orderUrl = (externalOrderId: string) => `/order/${encodeURIComponent(externalOrderId)}`

function goToOrder(id: string) {
  navigateTo(orderUrl(id))
}

interface OrderFromApi {
  external_order_id: string
  service: string
  order_date: string
  customer: string
  items: { item_id: string; item_name: string; quantity: number; status: string }[]
}

function orderToRow(order: OrderFromApi, index: number): TableRow {
  const itemCount = order.items?.length ?? 0
  const completedCount = order.items?.filter((i) => i.status?.toLowerCase() === 'completed').length ?? 0
  const itemsWithIssue = itemCount - completedCount
  const allCompleted = itemCount > 0 && completedCount === itemCount
  const anyInProgress = order.items?.some((i) => {
    const s = i.status?.toLowerCase()
    return s === 'picking' || s === 'in progress' || s === 'pending'
  })

  let status: string
  let statusClass: string
  if (allCompleted) {
    status = 'Completed'
    statusClass = 'completed'
  } else if (anyInProgress || itemsWithIssue > 0) {
    status = 'In picking'
    statusClass = 'picking'
  } else {
    status = 'Open'
    statusClass = 'open'
  }

  return {
    id: order.external_order_id,
    priority: 'Medium',
    priorityClass: 'medium',
    status,
    statusClass,
    picker: '',
    items: itemCount,
    itemsWithIssue,
    notes: ''
  }
}

interface TableRow {
  id: string
  priority: string
  priorityClass: string
  status: string
  statusClass: string
  picker: string
  items: number
  itemsWithIssue: number
  notes: string
}

// Demo rows matching the design (shown when no orders from API)
const DEMO_ROWS: TableRow[] = [
  { id: '1', priority: 'High', priorityClass: 'high', status: 'Completed', statusClass: 'completed', picker: 'Anna', items: 3, itemsWithIssue: 0, notes: 'Bla bla bla bla bla bla' },
  { id: '2', priority: 'Medium', priorityClass: 'medium', status: 'In picking', statusClass: 'picking', picker: 'John', items: 6, itemsWithIssue: 2, notes: '' },
  { id: '3', priority: 'Low', priorityClass: 'low', status: 'Open', statusClass: 'open', picker: 'Anna', items: 5, itemsWithIssue: 0, notes: '' }
]

const rows = computed<TableRow[]>(() => {
  const orders = data.value?.orders ?? []
  if (orders.length > 0) {
    return orders.map((o, i) => orderToRow(o, i))
  }
   return DEMO_ROWS
})

const openOrderCount = computed(() =>
    rows.value.filter((r) => r.statusClass !== 'completed').length
)

const searchQuery = ref('')
const isCreateOrderModalOpen = ref(false)

function openCreateOrderModal() {
  isCreateOrderModalOpen.value = true
}

function closeCreateOrderModal() {
  isCreateOrderModalOpen.value = false
}

async function handleOrderCreated() {
  closeCreateOrderModal()
  await refresh()
}

const filteredRows = computed(() => {
  const q = searchQuery.value?.toLowerCase().trim() ?? ''
  if (!q) return rows.value
  return rows.value.filter(
      (r) =>
          r.id.toLowerCase().includes(q) ||
          r.picker.toLowerCase().includes(q) ||
          r.notes.toLowerCase().includes(q)
  )
})
</script>

<template>
  <section class="overview-page">
    <div class="overview-content">
      <h1>{{ openOrderCount }} open orders</h1>

      <OverviewOrdersToolbar v-model="searchQuery" @add="openCreateOrderModal" />

      <p v-if="pending" class="loading">Loading...</p>
      <p v-else-if="error" class="error">Failed to load orders.</p>

      <div v-else class="table-wrap">
        <table>
          <OverviewOrdersTableHeader />
          <tbody>
          <tr v-for="row in filteredRows" :key="row.id" @click="goToOrder(row.id)"
              class="clickable-row">
            <td>{{ row.id }}</td>
            <td>
              <UiPillBadge :label="row.priority" :tone="row.priorityClass as 'high' | 'medium' | 'low'" />
            </td>
            <td>
              <UiPillBadge
                  :label="row.status"
                  :tone="row.statusClass as 'completed' | 'picking' | 'open'"
                  :icon="row.statusClass === 'completed' ? 'check' : row.statusClass === 'picking' ? 'picking' : 'open'"
              />
            </td>
            <td class="picker">{{ row.picker || '—' }}</td>
            <td class="numeric">{{ row.items }}</td>
            <td class="numeric">
                <span v-if="row.itemsWithIssue > 0" class="issue-count">
                  <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M12 4.5L2.5 20h19L12 4.5zm0 3.3l6.4 10.9H5.6L12 7.8zm-1.1 3.2h2.2v4.5h-2.2V11zm0 5.8h2.2V19h-2.2v-2.2z" />
                  </svg>
                  {{ row.itemsWithIssue }}
                </span>
              <span v-else>0</span>
            </td>
            <td class="notes">{{ row.notes }}</td>
          </tr>
          </tbody>
        </table>
      </div>
    </div>
  </section>

  <OverviewCreateOrderModal
    :model-value="isCreateOrderModalOpen"
    @update:model-value="isCreateOrderModalOpen = $event"
    @create="handleOrderCreated"
  />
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

tbody tr {
  transition: background 0.15s ease;
}

tbody tr:hover {
  background: #fafafa;
}

.picker {
  font-weight: 600;
}

.numeric {
  font-weight: 600;
}

.issue-count {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #d92626;
  font-weight: 600;
}

.issue-count svg {
  width: 18px;
  height: 18px;
  min-width: 18px;
  min-height: 18px;
  flex: 0 0 18px;
  fill: #ff2a22;
}

.notes {
  font-weight: 600;
  text-align: left;
  padding-left: 24px;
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

  tbody td {
    font-size: 12px;
    padding: 0 10px;
  }

  .notes {
    padding-left: 12px;
  }

  .clickable-row {
    cursor: pointer;
  }
}
</style>

