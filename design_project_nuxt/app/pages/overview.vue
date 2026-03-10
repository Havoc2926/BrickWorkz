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

interface PickerFromApi {
  id: string
  name: string
}

const STATUS_OPTIONS: Array<{ value: OrderStatus; label: string }> = [
  { value: "Picked", label: "Picked" },
  { value: "InProgress", label: "In progress" },
  { value: "Canceled", label: "Canceled" },
  { value: "Assigned", label: "Assigned" },
  { value: "Delivering", label: "Delivering" },
  { value: "Delivered", label: "Delivered" }
]

const PRIORITY_OPTIONS: Array<{ value: OrderPriority; label: string }> = [
  { value: "High", label: "High" },
  { value: "Medium", label: "Medium" },
  { value: "Low", label: "Low" }
]

const config = useRuntimeConfig()
const apiBase = import.meta.server ? config.apiBaseInternal : config.public.apiBase
const { role, authHeaders, token } = useAuthSession()
const authHeaderValue = computed(() => authHeaders.value)

const { data, pending, error, refresh } = await useFetch<{ orders: OrderFromApi[] }>(
  `${apiBase}/api/order`,
  {
    headers: authHeaderValue,
    watch: [authHeaderValue],
    server: false
  }
)
const rows = computed(() => data.value?.orders ?? [])
const canAssignPicker = computed(() => {
  const roleValue = role.value?.toLowerCase()
  return roleValue === "admin" || roleValue === "expediter"
})
const canEditStatusAndPriority = canAssignPicker

const searchQuery = ref("")
const isCreateOrderModalOpen = ref(false)
const pickerOptions = ref<PickerFromApi[]>([])
const pickerError = ref("")
const rowUpdating = ref<Record<string, boolean>>({})
const rowErrors = ref<Record<string, string>>({})

const openOrderCount = computed(() =>
  rows.value.filter((row) => row.status !== "Delivered" && row.status !== "Canceled").length
)

const filteredRows = computed(() => {
  const q = searchQuery.value.toLowerCase().trim()
  if (!q) return rows.value

  return rows.value.filter((r) =>
    r.external_order_id.toLowerCase().includes(q)
    || (r.picker_name ?? "").toLowerCase().includes(q)
    || r.customer.toLowerCase().includes(q)
  )
})

const rowClass = (row: OrderFromApi) => {
  return {
    "row-canceled": row.status === "Canceled"
  }
}

const orderUrl = (externalOrderId: string) => `/order/${encodeURIComponent(externalOrderId)}`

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

function goToOrder(id: string) {
  navigateTo(orderUrl(id))
}

function handleRowClick(event: MouseEvent, id: string) {
  const target = event.target as HTMLElement | null
  if (target?.closest(".inline-control")) {
    return
  }
  goToOrder(id)
}

async function loadPickers() {
  pickerError.value = ""
  if (!canAssignPicker.value || !token.value) {
    pickerOptions.value = []
    return
  }

  try {
    const response = await $fetch<{ pickers: PickerFromApi[] }>(`${apiBase}/api/order/pickers`, {
      headers: authHeaders.value
    })
    pickerOptions.value = response.pickers ?? []
  } catch {
    pickerError.value = "Failed to load picker list."
    pickerOptions.value = []
  }
}

function setRowUpdating(orderId: string, value: boolean) {
  rowUpdating.value = {
    ...rowUpdating.value,
    [orderId]: value
  }
}

function setRowError(orderId: string, errorMessage = "") {
  rowErrors.value = {
    ...rowErrors.value,
    [orderId]: errorMessage
  }
}

async function patchOrder(orderId: string, body: Record<string, string | null>) {
  if (!token.value) {
    setRowError(orderId, "You must be logged in.")
    return
  }

  setRowUpdating(orderId, true)
  setRowError(orderId, "")

  try {
    await $fetch(`${apiBase}/api/order/${encodeURIComponent(orderId)}`, {
      method: "PATCH",
      headers: authHeaders.value,
      body
    })
    await refresh()
  } catch (err: any) {
    const message = err?.data?.error ?? "Update failed."
    setRowError(orderId, message)
  } finally {
    setRowUpdating(orderId, false)
  }
}

async function onStatusChanged(orderId: string, event: Event) {
  if (!canEditStatusAndPriority.value) return
  const value = (event.target as HTMLSelectElement).value as OrderStatus

  if (value === "Canceled") {
    const confirmed = window.confirm("Are you sure you want to cancel this order?")
    if (!confirmed) {
      event.preventDefault()
      event.stopPropagation()
      return
    }
  }

  await patchOrder(orderId, { status: value })
}

async function onPriorityChanged(orderId: string, event: Event) {
  if (!canEditStatusAndPriority.value) return
  const value = (event.target as HTMLSelectElement).value as OrderPriority
  await patchOrder(orderId, { priority: value })
}

async function onPickerChanged(orderId: string, event: Event) {
  if (!canAssignPicker.value) return
  const pickerId = (event.target as HTMLSelectElement).value
  await patchOrder(orderId, { picker_id: pickerId || null })
}

watch([canAssignPicker, token], async () => {
  await loadPickers()
}, { immediate: true })
</script>

<template>
  <section class="overview-page">
    <div class="overview-content">
      <h1>{{ openOrderCount }} open orders</h1>

      <OverviewOrdersToolbar v-model="searchQuery" @add="openCreateOrderModal" />

      <p v-if="pending" class="loading">Loading...</p>
      <p v-else-if="error" class="error">Failed to load orders.</p>
      <p v-else-if="pickerError" class="error">{{ pickerError }}</p>

      <div v-else class="table-wrap">
        <table>
          <OverviewOrdersTableHeader />
          <tbody>
            <tr
              v-for="row in filteredRows"
              :key="row.external_order_id"
              class="clickable-row"
              :class="rowClass(row)"
              @click="handleRowClick($event, row.external_order_id)"
            >
              <td>{{ row.external_order_id }}</td>
              <td>
                <select
                  class="table-select inline-control"
                  :value="row.priority"
                  :disabled="!canEditStatusAndPriority || rowUpdating[row.external_order_id]"
                  @click.stop
                  @change="onPriorityChanged(row.external_order_id, $event)"
                >
                  <option v-for="option in PRIORITY_OPTIONS" :key="option.value" :value="option.value">{{ option.label }}</option>
                </select>
              </td>
              <td>
                <select
                  class="table-select inline-control"
                  :value="row.status"
                  :disabled="!canEditStatusAndPriority || rowUpdating[row.external_order_id]"
                  @click.stop
                  @change="onStatusChanged(row.external_order_id, $event)"
                >
                  <option v-for="option in STATUS_OPTIONS" :key="option.value" :value="option.value">{{ option.label }}</option>
                </select>
              </td>
              <td class="picker">
                <template v-if="canAssignPicker">
                  <select
                    class="table-select inline-control"
                    :value="row.picker_id ?? ''"
                    :disabled="rowUpdating[row.external_order_id]"
                    @click.stop
                    @change="onPickerChanged(row.external_order_id, $event)"
                  >
                    <option value="">Unassigned</option>
                    <option v-for="picker in pickerOptions" :key="picker.id" :value="picker.id">{{ picker.name }}</option>
                  </select>
                </template>
                <template v-else>
                  {{ row.picker_name || "Unassigned" }}
                </template>
              </td>
              <td class="numeric">{{ row.items?.length ?? 0 }}</td>
              <td class="numeric">0</td>
              <td class="notes">
                <span class="service-tag">{{ row.service }}</span>
              </td>
            </tr>
            <tr v-for="row in filteredRows" :key="`${row.external_order_id}-error`" v-show="rowErrors[row.external_order_id]">
              <td colspan="7" class="row-error">{{ rowErrors[row.external_order_id] }}</td>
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
  max-width: 1160px;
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

.table-select {
  min-height: 34px;
  min-width: 120px;
  border: 1px solid #d2dae7;
  border-radius: 8px;
  background: #fff;
  padding: 0 10px;
  font-size: 13px;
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

.row-error {
  text-align: left;
  color: #d92626;
  background: #fff5f5;
  font-weight: 600;
}

.clickable-row {
  cursor: pointer;
}

.row-canceled {
  background: #e0e0e0 !important;
  color: #8a8a8a;
}

.row-canceled select,
.row-canceled .service-tag {
  opacity: 0.6;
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
}
</style>
