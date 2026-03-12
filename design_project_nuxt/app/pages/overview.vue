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

const STATUS_FILTER_OPTIONS: Array<{ value: OrderStatus; label: string }> = [
  { value: "Picked", label: "Picked" },
  { value: "Assigned", label: "Assigned" },
  { value: "Delivering", label: "Delivering" },
  { value: "Delivered", label: "Delivered" },
  { value: "Canceled", label: "Canceled" }
]

const PRIORITY_FILTER_OPTIONS: Array<{ value: OrderPriority; label: string }> = [
  { value: "High", label: "High" },
  { value: "Medium", label: "Medium" },
  { value: "Low", label: "Low" }
]

const ITEM_RANGE_OPTIONS = [
  { value: "any", label: "Any range" },
  { value: "1-2", label: "1 - 2 items", min: 1, max: 2 },
  { value: "3-5", label: "3 - 5 items", min: 3, max: 5 },
  { value: "6-10", label: "6 - 10 items", min: 6, max: 10 },
  { value: "10+", label: "10+ items", min: 10 }
]

const ISSUE_FILTER_OPTIONS = [
  { value: "All", label: "All" },
  { value: "Yes", label: "Yes" },
  { value: "No", label: "No" }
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
const showFilters = ref(false)
const openDropdown = ref<string | null>(null)
const statusFilters = ref<OrderStatus[]>([])
const priorityFilters = ref<OrderPriority[]>([])
const selectedPickerId = ref("")
const pickerSearchQuery = ref("")
const itemRange = ref("any")
const issueFilter = ref<"All" | "Yes" | "No">("All")
const currentPage = ref(1)
const pageSize = ref(10)
const isCreateOrderModalOpen = ref(false)
const pickerOptions = ref<PickerFromApi[]>([])
const pickerError = ref("")
const rowUpdating = ref<Record<string, boolean>>({})
const rowErrors = ref<Record<string, string>>({})

const openOrderCount = computed(() =>
  rows.value.filter((row) => row.status !== "Delivered" && row.status !== "Canceled").length
)

const statusLabel = computed(() =>
  statusFilters.value.length ? statusFilters.value.join(", ") : "All statuses"
)

const priorityLabel = computed(() =>
  priorityFilters.value.length ? priorityFilters.value.join(", ") : "All priorities"
)

const pickerLabel = computed(() => {
  if (!selectedPickerId.value) return "All pickers"
  if (selectedPickerId.value === "__unassigned__") return "Unassigned"
  return pickerOptions.value.find((picker) => picker.id === selectedPickerId.value)?.name ?? "All pickers"
})

const itemsWithIssueCount = (row: OrderFromApi) => {
  const items = row.items ?? []
  return items.filter((item) => {
    const status = item.status?.toLowerCase() ?? ""
    return status.includes("issue") || status.includes("problem") || status.includes("missing")
  }).length
}

const matchesItemRange = (count: number) => {
  const range = ITEM_RANGE_OPTIONS.find((option) => option.value === itemRange.value)
  if (!range || range.value === "any") return true
  if (range.min != null && count < range.min) return false
  if (range.max != null && count > range.max) return false
  return true
}

const filteredRows = computed(() => {
  const q = searchQuery.value.toLowerCase().trim()
  const statusSet = new Set(statusFilters.value)
  const prioritySet = new Set(priorityFilters.value)

  return rows.value.filter((row) => {
    if (statusSet.size && !statusSet.has(row.status)) return false
    if (prioritySet.size && !prioritySet.has(row.priority)) return false
    if (selectedPickerId.value) {
      if (selectedPickerId.value === "__unassigned__") {
        if (row.picker_id) return false
      } else if (row.picker_id !== selectedPickerId.value) {
        return false
      }
    }
    if (!matchesItemRange(row.items?.length ?? 0)) return false
    const hasIssue = itemsWithIssueCount(row) > 0
    if (issueFilter.value === "Yes" && !hasIssue) return false
    if (issueFilter.value === "No" && hasIssue) return false

    if (!q) return true
    return (
      row.external_order_id.toLowerCase().includes(q)
      || (row.picker_name ?? "").toLowerCase().includes(q)
      || row.customer.toLowerCase().includes(q)
      || row.service.toLowerCase().includes(q)
    )
  })
})

const paginatedRows = computed(() => {
  const start = (currentPage.value - 1) * pageSize.value
  return filteredRows.value.slice(start, start + pageSize.value)
})

const pageCount = computed(() => Math.max(1, Math.ceil(filteredRows.value.length / pageSize.value)))

const paginationLabel = computed(() => {
  if (!filteredRows.value.length) return "Showing 0 - 0 of 0 orders"
  const start = (currentPage.value - 1) * pageSize.value + 1
  const end = Math.min(start + pageSize.value - 1, filteredRows.value.length)
  return `Showing ${start} - ${end} of ${filteredRows.value.length} orders`
})

const filteredPickerOptions = computed(() => {
  const query = pickerSearchQuery.value.toLowerCase().trim()
  if (!query) return pickerOptions.value
  return pickerOptions.value.filter((picker) => picker.name.toLowerCase().includes(query))
})

const activeFilterChips = computed(() => {
  const chips: Array<{ id: string; label: string; onRemove: () => void }> = []
  if (searchQuery.value.trim()) {
    chips.push({
      id: "search",
      label: `Search: ${searchQuery.value.trim()}`,
      onRemove: () => { searchQuery.value = "" }
    })
  }
  statusFilters.value.forEach((status) => {
    chips.push({
      id: `status-${status}`,
      label: `Status: ${STATUS_FILTER_OPTIONS.find((option) => option.value === status)?.label ?? status}`,
      onRemove: () => { statusFilters.value = statusFilters.value.filter((value) => value !== status) }
    })
  })
  priorityFilters.value.forEach((priority) => {
    chips.push({
      id: `priority-${priority}`,
      label: `Priority: ${priority}`,
      onRemove: () => { priorityFilters.value = priorityFilters.value.filter((value) => value !== priority) }
    })
  })
  if (selectedPickerId.value) {
    chips.push({
      id: "picker",
      label: `Picker: ${pickerLabel.value}`,
      onRemove: () => { selectedPickerId.value = "" }
    })
  }
  if (itemRange.value !== "any") {
    const label = ITEM_RANGE_OPTIONS.find((option) => option.value === itemRange.value)?.label ?? "Any range"
    chips.push({
      id: "items",
      label: `Items: ${label}`,
      onRemove: () => { itemRange.value = "any" }
    })
  }
  if (issueFilter.value !== "All") {
    chips.push({
      id: "issue",
      label: `Issue: ${issueFilter.value}`,
      onRemove: () => { issueFilter.value = "All" }
    })
  }
  return chips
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

function toggleFilters() {
  showFilters.value = !showFilters.value
}

function toggleDropdown(id: string) {
  openDropdown.value = openDropdown.value === id ? null : id
}

function closeDropdowns() {
  openDropdown.value = null
}

function toggleStatus(value: OrderStatus) {
  statusFilters.value = statusFilters.value.includes(value)
    ? statusFilters.value.filter((status) => status !== value)
    : [...statusFilters.value, value]
}

function togglePriority(value: OrderPriority) {
  priorityFilters.value = priorityFilters.value.includes(value)
    ? priorityFilters.value.filter((priority) => priority !== value)
    : [...priorityFilters.value, value]
}

function resetFilters() {
  searchQuery.value = ""
  statusFilters.value = []
  priorityFilters.value = []
  selectedPickerId.value = ""
  pickerSearchQuery.value = ""
  itemRange.value = "any"
  issueFilter.value = "All"
  currentPage.value = 1
  closeDropdowns()
}

function goToPage(page: number) {
  const target = Math.min(Math.max(page, 1), pageCount.value)
  currentPage.value = target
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

watch(filteredRows, () => {
  if (currentPage.value > pageCount.value) {
    currentPage.value = pageCount.value
  }
})

onMounted(() => {
  const handler = () => closeDropdowns()
  document.addEventListener("click", handler)
  onBeforeUnmount(() => {
    document.removeEventListener("click", handler)
  })
})
</script>

<template>
  <section class="overview-page">
    <div class="overview-content">
      <h1>{{ openOrderCount }} open orders</h1>

      <div class="filter-bar">
        <div class="filter-bar-left">
          <label class="search-field">
            <span class="sr-only">Search orders</span>
            <input
              v-model="searchQuery"
              type="search"
              placeholder="Search by Order ID, Notes, or Picker"
            />
            <span class="search-icon">Go</span>
          </label>

          <button class="filters-toggle" type="button" @click.stop="toggleFilters">
            Filters
            <span v-if="activeFilterChips.length" class="filters-count">{{ activeFilterChips.length }}</span>
          </button>

          <button class="reset-filters" type="button" @click="resetFilters">Reset filters</button>
        </div>

        <button class="add-order" type="button" @click="openCreateOrderModal">
          + Add order
        </button>
      </div>

      <div v-if="showFilters" class="filters-panel" @click.stop>
        <div class="filter-group">
          <span class="filter-label">Status</span>
          <div class="dropdown" :class="{ open: openDropdown === 'status' }">
            <button class="dropdown-trigger" type="button" @click.stop="toggleDropdown('status')">
              {{ statusLabel }}
              <span class="dropdown-caret">v</span>
            </button>
            <div class="dropdown-menu">
              <label class="dropdown-option">
                <input
                  type="checkbox"
                  :checked="statusFilters.length === 0"
                  @change="statusFilters = []"
                />
                All statuses
              </label>
              <label
                v-for="option in STATUS_FILTER_OPTIONS"
                :key="option.value"
                class="dropdown-option"
              >
                <input
                  type="checkbox"
                  :checked="statusFilters.includes(option.value)"
                  @change="toggleStatus(option.value)"
                />
                {{ option.label }}
              </label>
            </div>
          </div>
        </div>

        <div class="filter-group">
          <span class="filter-label">Priority</span>
          <div class="dropdown" :class="{ open: openDropdown === 'priority' }">
            <button class="dropdown-trigger" type="button" @click.stop="toggleDropdown('priority')">
              {{ priorityLabel }}
              <span class="dropdown-caret">v</span>
            </button>
            <div class="dropdown-menu">
              <label class="dropdown-option">
                <input
                  type="checkbox"
                  :checked="priorityFilters.length === 0"
                  @change="priorityFilters = []"
                />
                All priorities
              </label>
              <label
                v-for="option in PRIORITY_FILTER_OPTIONS"
                :key="option.value"
                class="dropdown-option"
              >
                <input
                  type="checkbox"
                  :checked="priorityFilters.includes(option.value)"
                  @change="togglePriority(option.value)"
                />
                {{ option.label }}
              </label>
            </div>
          </div>
        </div>

        <div class="filter-group">
          <span class="filter-label">Assigned picker</span>
          <div class="dropdown" :class="{ open: openDropdown === 'picker' }">
            <button class="dropdown-trigger" type="button" @click.stop="toggleDropdown('picker')">
              {{ pickerLabel }}
              <span class="dropdown-caret">v</span>
            </button>
            <div class="dropdown-menu">
              <input
                v-model="pickerSearchQuery"
                class="dropdown-search"
                type="search"
                placeholder="Search picker"
              />
              <button class="dropdown-chip" type="button" @click="selectedPickerId = ''">All pickers</button>
              <button class="dropdown-chip" type="button" @click="selectedPickerId = '__unassigned__'">Unassigned</button>
              <button
                v-for="picker in filteredPickerOptions"
                :key="picker.id"
                class="dropdown-chip"
                type="button"
                :class="{ selected: picker.id === selectedPickerId }"
                @click="selectedPickerId = picker.id"
              >
                {{ picker.name }}
              </button>
            </div>
          </div>
        </div>

        <div class="filter-group">
          <span class="filter-label">Number of items</span>
          <div class="dropdown" :class="{ open: openDropdown === 'items' }">
            <button class="dropdown-trigger" type="button" @click.stop="toggleDropdown('items')">
              {{ ITEM_RANGE_OPTIONS.find((option) => option.value === itemRange)?.label ?? "Any range" }}
              <span class="dropdown-caret">v</span>
            </button>
            <div class="dropdown-menu">
              <button
                v-for="option in ITEM_RANGE_OPTIONS"
                :key="option.value"
                class="dropdown-chip"
                type="button"
                :class="{ selected: option.value === itemRange }"
                @click="itemRange = option.value"
              >
                {{ option.label }}
              </button>
            </div>
          </div>
        </div>

        <div class="filter-group">
          <span class="filter-label">Items with issue</span>
          <div class="dropdown" :class="{ open: openDropdown === 'issue' }">
            <button class="dropdown-trigger" type="button" @click.stop="toggleDropdown('issue')">
              {{ ISSUE_FILTER_OPTIONS.find((option) => option.value === issueFilter)?.label ?? "All" }}
              <span class="dropdown-caret">v</span>
            </button>
            <div class="dropdown-menu">
              <button
                v-for="option in ISSUE_FILTER_OPTIONS"
                :key="option.value"
                class="dropdown-chip"
                type="button"
                :class="{ selected: option.value === issueFilter }"
                @click="issueFilter = option.value"
              >
                {{ option.label }}
              </button>
            </div>
          </div>
        </div>
      </div>

      <div class="active-filters">
        <span class="active-label">Active filters:</span>
        <div class="active-chips">
          <button
            v-for="chip in activeFilterChips"
            :key="chip.id"
            class="filter-chip"
            type="button"
            @click="chip.onRemove"
          >
            {{ chip.label }}
            <span class="chip-close">x</span>
          </button>
          <span v-if="!activeFilterChips.length" class="active-empty">None</span>
        </div>
      </div>

      <p v-if="pending" class="loading">Loading...</p>
      <p v-else-if="error" class="error">Failed to load orders.</p>
      <p v-else-if="pickerError" class="error">{{ pickerError }}</p>

      <div v-else class="table-wrap">
        <table>
          <thead>
            <tr>
              <th>Order ID</th>
              <th>Priority</th>
              <th>Order status</th>
              <th>Assigned picker</th>
              <th>Number of items</th>
              <th>Items with issue</th>
              <th>Notes</th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="row in paginatedRows"
              :key="row.external_order_id"
              class="clickable-row"
              :class="rowClass(row)"
              @click="handleRowClick($event, row.external_order_id)"
            >
              <td data-label="Order ID">{{ row.external_order_id }}</td>
              <td data-label="Priority">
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
              <td data-label="Order status">
                <select
                  class="table-select inline-control status-select"
                  :value="row.status"
                  :disabled="!canEditStatusAndPriority || rowUpdating[row.external_order_id]"
                  @click.stop
                  @change="onStatusChanged(row.external_order_id, $event)"
                >
                  <option v-for="option in STATUS_OPTIONS" :key="option.value" :value="option.value">{{ option.label }}</option>
                </select>
              </td>
              <td data-label="Assigned picker" class="picker">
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
              <td data-label="Number of items" class="numeric">{{ row.items?.length ?? 0 }}</td>
              <td data-label="Items with issue" class="numeric">{{ itemsWithIssueCount(row) }}</td>
              <td data-label="Notes" class="notes">
                <span class="service-tag">{{ row.service }}</span>
              </td>
            </tr>
            <tr v-for="row in paginatedRows" :key="`${row.external_order_id}-error`" v-show="rowErrors[row.external_order_id]">
              <td colspan="7" class="row-error">{{ rowErrors[row.external_order_id] }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <div class="table-footer">
        <span class="pagination-label">{{ paginationLabel }}</span>
        <div class="pagination-controls">
          <label class="page-size">
            <select v-model.number="pageSize">
              <option :value="10">10 / page</option>
            </select>
          </label>
          <button type="button" class="page-btn" :disabled="currentPage === 1" @click="goToPage(currentPage - 1)">
            <
          </button>
          <span class="page-number">{{ currentPage }}</span>
          <button
            type="button"
            class="page-btn"
            :disabled="currentPage >= pageCount"
            @click="goToPage(currentPage + 1)"
          >
            >
          </button>
        </div>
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
  background: #f4f6fb;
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

.filter-bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 18px;
  flex-wrap: wrap;
}

.filter-bar-left {
  display: flex;
  align-items: center;
  gap: 12px;
  flex-wrap: wrap;
}

.search-field {
  position: relative;
  min-width: 320px;
  flex: 1;
}

.search-field input {
  width: 100%;
  height: 42px;
  border-radius: 999px;
  border: 1px solid #e0e6f1;
  padding: 0 48px 0 16px;
  font-size: 14px;
  background: #fff;
  color: #14213d;
}

.search-icon {
  position: absolute;
  right: 16px;
  top: 50%;
  transform: translateY(-50%);
  font-size: 12px;
  font-weight: 700;
  color: #7c8aa8;
}

.filters-toggle {
  height: 40px;
  border-radius: 999px;
  border: none;
  background: #eef2f9;
  padding: 0 18px;
  font-weight: 600;
  color: #1c2e53;
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.filters-count {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 22px;
  height: 22px;
  border-radius: 999px;
  background: #f58627;
  color: #fff;
  font-size: 12px;
  font-weight: 700;
}

.reset-filters {
  border: none;
  background: transparent;
  color: #647089;
  font-weight: 600;
}

.add-order {
  height: 42px;
  border-radius: 14px;
  background: #f58627;
  color: #fff;
  border: none;
  padding: 0 22px;
  font-weight: 700;
}

.filters-panel {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
  gap: 16px;
  background: #fff;
  border-radius: 16px;
  padding: 16px;
  box-shadow: 0 8px 20px rgba(26, 44, 80, 0.08);
  margin-bottom: 14px;
}

.filter-group {
  display: flex;
  flex-direction: column;
  gap: 8px;
  color: #304064;
  font-size: 13px;
  font-weight: 600;
}

.filter-label {
  font-size: 12px;
  color: #556381;
}

.dropdown {
  position: relative;
}

.dropdown-trigger {
  width: 100%;
  height: 40px;
  border-radius: 12px;
  border: 1px solid #e2e7f2;
  background: #fff;
  padding: 0 12px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  color: #1b2b4f;
  font-weight: 600;
}

.dropdown-caret {
  color: #7b89a8;
}

.dropdown-menu {
  position: absolute;
  left: 0;
  right: 0;
  top: calc(100% + 8px);
  background: #fff;
  border-radius: 12px;
  box-shadow: 0 12px 24px rgba(17, 34, 68, 0.12);
  padding: 12px;
  display: none;
  flex-direction: column;
  gap: 8px;
  z-index: 10;
  max-height: 260px;
  overflow: auto;
}

.dropdown.open .dropdown-menu {
  display: flex;
}

.dropdown-option {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
  color: #1b2b4f;
  font-weight: 500;
}

.dropdown-search {
  height: 36px;
  border-radius: 10px;
  border: 1px solid #e3e8f3;
  padding: 0 12px;
  font-size: 13px;
}

.dropdown-chip {
  border: 1px solid #e6eaf4;
  border-radius: 999px;
  background: #f6f8fc;
  padding: 6px 12px;
  text-align: left;
  font-size: 13px;
  color: #1f2f55;
}

.dropdown-chip.selected {
  background: #e7efff;
  border-color: #bfd2ff;
  color: #27426b;
  font-weight: 600;
}

.active-filters {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 8px 0 20px;
  border-bottom: 1px solid #e7ebf4;
  margin-bottom: 18px;
  flex-wrap: wrap;
}

.active-label {
  font-size: 13px;
  color: #5c6a86;
  font-weight: 600;
}

.active-chips {
  display: flex;
  gap: 10px;
  flex-wrap: wrap;
}

.filter-chip {
  border-radius: 999px;
  border: none;
  background: #edf2ff;
  color: #2a3b62;
  padding: 6px 12px;
  font-size: 12px;
  font-weight: 600;
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.chip-close {
  font-size: 14px;
  color: #8a97b3;
}

.active-empty {
  font-size: 12px;
  color: #9aa5be;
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
  background: #fff;
  border-radius: 16px;
  overflow: hidden;
  box-shadow: 0 16px 30px rgba(19, 32, 64, 0.08);
}

thead th {
  background: #1f3f6d;
  color: #f8fbff;
  font-size: 13px;
  font-weight: 700;
  padding: 14px 12px;
  text-align: center;
}

tbody td {
  height: 56px;
  padding: 0 14px;
  border-bottom: 1px solid #edf0f6;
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
  border: 1px solid #dbe2ef;
  border-radius: 8px;
  background: #fff;
  padding: 0 10px;
  font-size: 13px;
}

.status-select {
  background: #eef3ff;
  border-color: #d5def4;
  color: #27426b;
  font-weight: 600;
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
  background: #f1f4ff;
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

.table-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-top: 16px;
  color: #5c6a86;
  font-size: 13px;
}

.pagination-controls {
  display: flex;
  align-items: center;
  gap: 10px;
}

.page-size select {
  border-radius: 10px;
  border: 1px solid #e2e7f2;
  padding: 6px 10px;
  background: #fff;
}

.page-btn {
  width: 34px;
  height: 34px;
  border-radius: 50%;
  border: 1px solid #e2e7f2;
  background: #fff;
  color: #1f2f55;
  font-size: 18px;
}

.page-btn:disabled {
  opacity: 0.4;
}

.page-number {
  width: 34px;
  height: 34px;
  border-radius: 50%;
  background: #ffe8d4;
  color: #f58627;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-weight: 700;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  padding: 0;
  margin: -1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  border: 0;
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

@media (max-width: 900px) {
  .overview-page {
    padding: 28px 16px;
  }

  h1 {
    font-size: 32px;
    margin-bottom: 20px;
  }

  .filter-bar {
    flex-direction: column;
    align-items: stretch;
  }

  .filter-bar-left {
    width: 100%;
    flex-direction: column;
    align-items: stretch;
  }

  .search-field {
    min-width: 0;
  }

  .filters-toggle,
  .reset-filters,
  .add-order {
    width: 100%;
    justify-content: center;
  }

  .filters-panel {
    grid-template-columns: 1fr;
  }

  .active-filters {
    flex-direction: column;
    align-items: flex-start;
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
    background: #fefefe;
    border-radius: 16px;
    box-shadow: 0 12px 24px rgba(19, 32, 64, 0.12);
    border: 1px solid #e3e8f3;
    overflow: hidden;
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

  tbody td:first-child {
    background: #27426b;
    color: #fff;
    font-weight: 700;
    font-size: 15px;
    padding: 14px;
    border-bottom: 1px solid rgba(255, 255, 255, 0.15);
  }

  tbody td:first-child::before {
    color: rgba(255, 255, 255, 0.7);
  }

  tbody td:not(:first-child) {
    background: #ffffff;
  }

  tbody td:not(:first-child) + td:not(:first-child) {
    border-top: 1px dashed #edf1f7;
  }

  .table-select {
    width: 100%;
  }

  .notes {
    padding-left: 14px;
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
    font-size: 13px;
    padding: 10px 12px;
  }

  .table-footer {
    flex-direction: column;
    gap: 12px;
    align-items: flex-start;
  }

  table {
    min-width: 0;
  }
}
</style>

