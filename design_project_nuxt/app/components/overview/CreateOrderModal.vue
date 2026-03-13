<script setup lang="ts">
interface InventoryItem {
  id: string
  name: string
  available: number
  price: number
}

interface PickerFromApi {
  id: string
  name: string
}

const props = defineProps<{
  modelValue: boolean
}>()

const emit = defineEmits<{
  'update:modelValue': [value: boolean]
  create: []
}>()

const modalPanelRef = ref<HTMLElement | null>(null)
let previousFocused: HTMLElement | null = null
const config = useRuntimeConfig()
const apiBase = import.meta.server ? config.apiBaseInternal : config.public.apiBase
const { authHeaders } = useAuthSession()
const pickerError = ref("")
const inventory = ref<InventoryItem[]>([])
const isLoadingItems = ref(false)
const isSubmitting = ref(false)

const formError = ref('')

const pickerOptions = ref<PickerFromApi[]>([])
const searchQuery = ref('')
const priority = ref<'high' | 'medium' | 'low'>('medium')
const assignedPicker = ref('')
const notes = ref('')

const draftQuantities = ref<Record<string, number>>({})
const selectedItemQuantities = ref<Record<string, number>>({})

const filteredInventory = computed(() => {
  const q = searchQuery.value.trim().toLowerCase()
  if (!q) return inventory.value
  return inventory.value.filter(item =>
    item.name.toLowerCase().includes(q) || item.id.toLowerCase().includes(q)
  )
})

const selectedItems = computed(() => {
  return inventory.value
    .filter(item => (selectedItemQuantities.value[item.id] ?? 0) > 0)
    .map(item => ({
      id: item.id,
      name: item.name,
      quantity: selectedItemQuantities.value[item.id],
      price: item.price
    }))
})

const numberOfItems = computed(() =>
  selectedItems.value.reduce((sum, item) => sum + item.quantity, 0)
)

const totalAmount = computed(() =>
  selectedItems.value.reduce((sum, item) => sum + (item.price * item.quantity), 0)
)

const canCreateOrder = computed(() =>
  Boolean(assignedPicker.value) && numberOfItems.value > 0 && !isSubmitting.value
)

const assignedPickerName = computed(() =>
  pickerOptions.value.find((picker) => picker.id === assignedPicker.value)?.name ?? ''
)

function closeModal() {
  emit('update:modelValue', false)
}

function getDraftQuantity(item: InventoryItem): number {
  const current = draftQuantities.value[item.id]
  if (!current || current < 1) return 1
  return Math.min(current, item.available || 1)
}

function setDraftQuantity(item: InventoryItem, nextValue: number) {
  const clamped = Math.max(1, Math.min(nextValue, Math.max(1, item.available)))
  draftQuantities.value[item.id] = clamped
}

function addItem(item: InventoryItem) {
  if (item.available <= 0) return

  const quantityToAdd = Math.min(getDraftQuantity(item), item.available)
  const existingQuantity = selectedItemQuantities.value[item.id] ?? 0
  const nextQuantity = Math.min(item.available, existingQuantity + quantityToAdd)
  selectedItemQuantities.value[item.id] = nextQuantity
}

function setSelectedQuantity(itemId: string, nextValue: number) {
  const item = inventory.value.find(i => i.id === itemId)
  if (!item) return

  const clamped = Math.max(1, Math.min(nextValue, item.available))
  selectedItemQuantities.value[itemId] = clamped
}

function increaseSelectedQuantity(itemId: string) {
  const current = selectedItemQuantities.value[itemId] ?? 1
  setSelectedQuantity(itemId, current + 1)
}

function decreaseSelectedQuantity(itemId: string) {
  const current = selectedItemQuantities.value[itemId] ?? 1
  if (current <= 1) {
    delete selectedItemQuantities.value[itemId]
    return
  }
  setSelectedQuantity(itemId, current - 1)
}

function removeSelectedItem(itemId: string) {
  delete selectedItemQuantities.value[itemId]
}

function resetFormState() {
  searchQuery.value = ''
  priority.value = 'medium'
  assignedPicker.value = ''
  notes.value = ''
  formError.value = ''
  draftQuantities.value = {}
  selectedItemQuantities.value = {}
}

async function loadInventory() {
  isLoadingItems.value = true
  formError.value = ''

  try {
    const response = await $fetch<{ items: Array<{ item_id: string; item_name: string; price: number }> }>(`${apiBase}/api/item`)
    inventory.value = (response.items ?? []).map(item => ({
      id: item.item_id,
      name: item.item_name,
      price: Number(item.price ?? 0),
      available: 9999
    }))
  } catch (error) {
    console.error(error)
    formError.value = 'Failed to load items from database.'
    inventory.value = []
  } finally {
    isLoadingItems.value = false
  }
}

async function loadPickers() {
  pickerError.value = ''

  try {
    const response = await $fetch<{ pickers: PickerFromApi[] }>(`${apiBase}/api/order/pickers`, {
      headers: authHeaders.value
    })
    pickerOptions.value = response.pickers ?? []
  } catch (error) {
    console.error(error)
    pickerError.value = 'Failed to load picker list.'
    pickerOptions.value = []
  }
}

function generateExternalOrderId() {
  const now = new Date()
  const stamp = now.toISOString().replace(/[-:T.Z]/g, '').slice(0, 14)
  const random = Math.floor(Math.random() * 1000).toString().padStart(3, '0')
  return `ORD-${stamp}-${random}`
}

async function submitCreateOrder() {
  if (!canCreateOrder.value) return

  isSubmitting.value = true
  formError.value = ''
  const orderDate = new Date().toISOString()

  try {
    await $fetch(`${apiBase}/api/order`, {
      method: 'POST',
      headers: authHeaders.value,
      body: {
        external_order_id: generateExternalOrderId(),
        service: 'offline',
        order_date: orderDate,
        customer: assignedPickerName.value.trim(),
        priority: priority.value,
        subtotal: Number(totalAmount.value.toFixed(3)),
        grand_total: Number(totalAmount.value.toFixed(3)),
        payment: 0,
        currency: 'EUR',
        picker_id: assignedPicker.value || null,
        line_items: selectedItems.value.map(item => ({
          item_id: item.id,
          quantity: item.quantity,
          status: 'Pending'
        }))
      }
    })

    emit('create')
    closeModal()
    resetFormState()
  } catch (error) {
    console.error(error)
    formError.value = 'Failed to create order. Please try again.'
  } finally {
    isSubmitting.value = false
  }
}

function handleOverlayClick(event: MouseEvent) {
  if (event.target === event.currentTarget) {
    closeModal()
  }
}

function getFocusableElements(): HTMLElement[] {
  if (!modalPanelRef.value) return []

  return Array.from(
    modalPanelRef.value.querySelectorAll<HTMLElement>(
      'button:not([disabled]), [href], input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])'
    )
  )
}

function handleKeydown(event: KeyboardEvent) {
  if (!props.modelValue) return

  if (event.key === 'Escape') {
    event.preventDefault()
    closeModal()
    return
  }

  if (event.key !== 'Tab') return

  const focusable = getFocusableElements()
  if (focusable.length === 0) return

  const first = focusable[0]
  const last = focusable[focusable.length - 1]
  const current = document.activeElement as HTMLElement | null

  if (event.shiftKey && current === first) {
    event.preventDefault()
    last.focus()
  } else if (!event.shiftKey && current === last) {
    event.preventDefault()
    first.focus()
  }
}

watch(
  () => props.modelValue,
  async (isOpen) => {
    if (isOpen) {
      previousFocused = document.activeElement as HTMLElement | null
      document.body.style.overflow = 'hidden'
      document.addEventListener('keydown', handleKeydown)
      await Promise.all([loadInventory(), loadPickers()])
      await nextTick()
      getFocusableElements()[0]?.focus()
    } else {
      document.body.style.overflow = ''
      document.removeEventListener('keydown', handleKeydown)
      previousFocused?.focus()
    }
  }
)

onUnmounted(() => {
  document.body.style.overflow = ''
  document.removeEventListener('keydown', handleKeydown)
})
</script>

<template>
  <Teleport to="body">
    <div
      v-if="modelValue"
      class="modal-overlay"
      @click="handleOverlayClick"
    >
      <section
        ref="modalPanelRef"
        class="modal-panel"
        role="dialog"
        aria-modal="true"
        aria-label="Create order"
      >
        <header class="modal-header">
          <h2>Create order</h2>
          <button class="close-btn" type="button" aria-label="Close" @click="closeModal">x</button>
        </header>

        <div class="modal-body">
          <div class="left-column">
            <section class="card">
              <h3>Order details</h3>

              <div class="field-group">
                <label class="label">Priority</label>
                <div class="priority-row">
                  <button
                    class="priority-pill high"
                    :class="{ active: priority === 'high' }"
                    type="button"
                    @click="priority = 'high'"
                  >
                    High
                  </button>
                  <button
                    class="priority-pill medium"
                    :class="{ active: priority === 'medium' }"
                    type="button"
                    @click="priority = 'medium'"
                  >
                    Medium
                  </button>
                  <button
                    class="priority-pill low"
                    :class="{ active: priority === 'low' }"
                    type="button"
                    @click="priority = 'low'"
                  >
                    Low
                  </button>
                </div>
              </div>

              <div class="field-group">
                <label class="label" for="assigned-picker">Customer / assigned picker</label>
                <select id="assigned-picker" v-model="assignedPicker" class="input">
                  <option value="">Select customer</option>
                  <option v-for="picker in pickerOptions" :key="picker.id" :value="picker.id">{{ picker.name }}</option>
                </select>
                <p v-if="pickerError" class="field-error">{{ pickerError }}</p>
              </div>

              <div class="field-group">
                <label class="label" for="order-notes">Notes</label>
                <textarea id="order-notes" v-model="notes" class="input textarea" rows="3" placeholder="Add notes..." />
              </div>

              <div class="readonly-row">
                <div class="readonly-box">
                  <span class="label">Order status</span>
                  <span class="status-pill">Open</span>
                </div>
                <div class="readonly-box">
                  <span class="label">Number of items</span>
                  <span class="value">{{ numberOfItems }}</span>
                </div>
                <div class="readonly-box">
                  <span class="label">Items with issue</span>
                  <span class="value">0</span>
                </div>
              </div>

              <div class="readonly-row">
                <div class="readonly-box">
                  <span class="label">Payment</span>
                  <span class="value">Offline</span>
                </div>
                <div class="readonly-box">
                  <span class="label">Currency</span>
                  <span class="value">EUR</span>
                </div>
                <div class="readonly-box">
                  <span class="label">Order time</span>
                  <span class="value">{{ new Date().toLocaleTimeString() }}</span>
                </div>
              </div>
            </section>

            <section class="card">
              <div class="inventory-header">
                <h3>Inventory picker</h3>
                <input
                  v-model="searchQuery"
                  type="text"
                  class="inventory-search"
                  placeholder="Search item..."
                >
              </div>

              <div class="inventory-table-wrap">
                <table class="inventory-table">
                  <thead>
                    <tr>
                      <th>Item</th>
                      <th>Price</th>
                      <th>Available</th>
                      <th>Qty</th>
                      <th />
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="item in filteredInventory" :key="item.id">
                      <td class="item-cell">
                        <strong>{{ item.name }}</strong>
                        <span>#{{ item.id }}</span>
                      </td>
                      <td>&euro; {{ item.price.toFixed(2) }}</td>
                      <td>{{ item.available }}</td>
                      <td>
                        <div class="qty-control">
                          <button type="button" :disabled="item.available === 0" @click="setDraftQuantity(item, getDraftQuantity(item) - 1)">-</button>
                          <input
                            :value="getDraftQuantity(item)"
                            type="number"
                            min="1"
                            :max="Math.max(1, item.available)"
                            :disabled="item.available === 0"
                            @input="setDraftQuantity(item, Number(($event.target as HTMLInputElement).value))"
                          >
                          <button type="button" :disabled="item.available === 0" @click="setDraftQuantity(item, getDraftQuantity(item) + 1)">+</button>
                        </div>
                      </td>
                      <td>
                        <button class="add-item-btn" type="button" :disabled="item.available === 0" @click="addItem(item)">
                          Add
                        </button>
                      </td>
                    </tr>
                  </tbody>
                </table>
              </div>

              <p v-if="isLoadingItems" class="empty-state">Loading items from database...</p>
              <p v-if="formError" class="empty-state">{{ formError }}</p>
            </section>
          </div>

          <aside class="right-column">
            <section class="card sticky-card">
              <h3>Selected items</h3>

              <div v-if="selectedItems.length === 0" class="empty-state">
                No items selected.
              </div>

              <ul v-else class="selected-list">
                <li v-for="item in selectedItems" :key="item.id" class="selected-row">
                  <div>
                    <strong>{{ item.name }}</strong>
                    <span>#{{ item.id }}</span>
                  </div>
                  <div class="selected-actions">
                    <div class="qty-control">
                      <button type="button" @click="decreaseSelectedQuantity(item.id)">-</button>
                      <input
                        :value="item.quantity"
                        type="number"
                        min="1"
                        :max="inventory.find(i => i.id === item.id)?.available ?? 1"
                        @input="setSelectedQuantity(item.id, Number(($event.target as HTMLInputElement).value))"
                      >
                      <button type="button" @click="increaseSelectedQuantity(item.id)">+</button>
                    </div>
                    <button class="remove-btn" type="button" @click="removeSelectedItem(item.id)">Remove</button>
                  </div>
                </li>
              </ul>

              <div class="totals">
                <span>Total quantity</span>
                <strong>{{ numberOfItems }}</strong>
              </div>
              <div class="totals">
                <span>Total (EUR)</span>
                <strong>&euro; {{ totalAmount.toFixed(2) }}</strong>
              </div>

              <div class="modal-actions">
                <button class="secondary-btn" type="button" @click="closeModal">Cancel</button>
                <button class="primary-btn" type="button" :disabled="!canCreateOrder" @click="submitCreateOrder">
                  {{ isSubmitting ? 'Creating...' : 'Create order' }}
                </button>
              </div>
            </section>
          </aside>
        </div>
      </section>
    </div>
  </Teleport>
</template>

<style scoped>
.modal-overlay {
  position: fixed;
  inset: 0;
  background: rgba(11, 17, 29, 0.45);
  display: grid;
  place-items: center;
  z-index: 1200;
  padding: 24px;
}

.modal-panel {
  width: min(1180px, 100%);
  max-height: min(92vh, 900px);
  overflow: auto;
  background: #fff;
  border-radius: 16px;
  box-shadow: 0 20px 55px rgba(0, 0, 0, 0.22);
  padding: 24px;
}

.modal-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 20px;
}

.modal-header h2 {
  margin: 0;
  color: #27426b;
  font-size: 28px;
  font-weight: 700;
}

.close-btn {
  border: 0;
  width: 36px;
  height: 36px;
  border-radius: 8px;
  background: #f2f4f8;
  color: #3a3a3a;
  cursor: pointer;
}

.modal-body {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 330px;
  gap: 24px;
}

.left-column {
  display: grid;
  gap: 16px;
}

.right-column {
  align-self: start;
}

.sticky-card {
  position: sticky;
  top: 0;
}

.card {
  border: 1px solid #e7e9ee;
  border-radius: 14px;
  padding: 16px;
  background: #fff;
}

.card h3 {
  margin: 0 0 12px;
  font-size: 18px;
  color: #1f2633;
}

.field-group {
  margin-bottom: 12px;
}

.field-error {
  margin: 6px 0 0;
  color: #cc3030;
  font-size: 12px;
}

.label {
  display: block;
  font-size: 12px;
  color: #49566b;
  margin-bottom: 6px;
  font-weight: 600;
}

.priority-row {
  display: flex;
  gap: 8px;
}

.priority-pill {
  min-height: 30px;
  padding: 0 12px;
  border-radius: 999px;
  border: 2px solid transparent;
  color: #fff;
  cursor: pointer;
  font-size: 13px;
}

.priority-pill.high {
  background: #ff2b23;
}

.priority-pill.medium {
  background: #f6ab3a;
}

.priority-pill.low {
  background: #efd37a;
  color: #fff;
}

.priority-pill.active {
  border-color: #27426b;
}

.input {
  width: 100%;
  min-height: 38px;
  border: 1px solid #d8deea;
  border-radius: 10px;
  padding: 0 12px;
  box-sizing: border-box;
  font-size: 14px;
}

.textarea {
  min-height: 86px;
  padding: 10px 12px;
  resize: vertical;
}

.readonly-row {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.readonly-box {
  background: #f7f9fc;
  border-radius: 10px;
  padding: 10px;
}

.status-pill {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 26px;
  border-radius: 999px;
  padding: 0 12px;
  font-size: 12px;
  color: #fff;
  background: #9b3de7;
}

.value {
  font-size: 16px;
  font-weight: 700;
  color: #243247;
}

.inventory-header {
  display: flex;
  gap: 12px;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 12px;
}

.inventory-search {
  width: min(280px, 100%);
  min-height: 36px;
  border: 1px solid #d8deea;
  border-radius: 999px;
  padding: 0 12px;
}

.inventory-table-wrap {
  overflow: auto;
}

.inventory-table {
  width: 100%;
  min-width: 560px;
  border-collapse: collapse;
}

.inventory-table thead tr {
  background: #27426b;
}

.inventory-table th {
  color: #fff;
  font-size: 12px;
  font-weight: 500;
  text-align: center;
  padding: 10px 8px;
}

.inventory-table th:first-child {
  border-top-left-radius: 10px;
  border-bottom-left-radius: 10px;
  text-align: left;
  padding-left: 12px;
}

.inventory-table th:last-child {
  border-top-right-radius: 10px;
  border-bottom-right-radius: 10px;
}

.inventory-table td {
  text-align: center;
  padding: 10px 8px;
  border-bottom: 1px solid #e8ecf3;
  font-size: 13px;
}

.item-cell {
  text-align: left;
}

.item-cell strong,
.selected-row strong {
  display: block;
  color: #212c3f;
}

.item-cell span,
.selected-row span {
  color: #6f7b8f;
  font-size: 12px;
}

.qty-control {
  display: inline-flex;
  align-items: center;
  border: 1px solid #d5dcea;
  border-radius: 8px;
  overflow: hidden;
}

.qty-control button {
  border: 0;
  width: 28px;
  height: 30px;
  background: #f4f6fa;
  cursor: pointer;
}

.qty-control input {
  border: 0;
  width: 44px;
  height: 30px;
  text-align: center;
  outline: none;
}

.add-item-btn {
  border: 0;
  min-height: 30px;
  padding: 0 12px;
  border-radius: 8px;
  background: #f58627;
  color: #fff;
  cursor: pointer;
  font-size: 12px;
}

.add-item-btn:disabled,
.qty-control button:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.empty-state {
  color: #738099;
  font-size: 14px;
  margin-bottom: 12px;
}

.selected-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  gap: 10px;
  margin-bottom: 14px;
}

.selected-row {
  border: 1px solid #e7eaf1;
  border-radius: 10px;
  padding: 10px;
  display: grid;
  gap: 8px;
}

.selected-actions {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.remove-btn {
  border: 0;
  background: transparent;
  color: #cc3030;
  cursor: pointer;
  font-size: 12px;
  font-weight: 600;
}

.totals {
  border-top: 1px solid #e7eaf1;
  padding-top: 12px;
  margin-top: 8px;
  display: flex;
  justify-content: space-between;
  align-items: center;
  font-size: 14px;
}

.modal-actions {
  margin-top: 16px;
  display: flex;
  gap: 10px;
  justify-content: flex-end;
}

.secondary-btn,
.primary-btn {
  min-height: 38px;
  border-radius: 10px;
  padding: 0 14px;
  cursor: pointer;
}

.secondary-btn {
  border: 1px solid #c8d0de;
  background: #fff;
  color: #2f405c;
}

.primary-btn {
  border: 0;
  background: #f58627;
  color: #fff;
}

.primary-btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

button:focus-visible,
input:focus-visible,
select:focus-visible,
textarea:focus-visible {
  outline: 2px solid #27426b;
  outline-offset: 1px;
}

@media (max-width: 1024px) {
  .modal-panel {
    padding: 16px;
  }

  .modal-body {
    grid-template-columns: 1fr;
  }

  .sticky-card {
    position: static;
  }
}
</style>
