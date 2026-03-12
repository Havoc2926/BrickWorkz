<script setup lang="ts">
definePageMeta({ middleware: ["auth"] })

interface ItemFromApi {
  item_id: string
  item_type_id: string
  color_id: number
  item_name: string
  item_type_name: string
  color_name: string
  condition: string
  remarks: string
  lot_id: string
  price: number
}

interface OrderItemRef {
  item_id: string
}

interface OrderFromApi {
  items: OrderItemRef[]
}

interface IssueRow {
  id: string
  external_order_id: string
  item_id?: string | null
  description: string
  status: "Open" | "Resolved" | "InProgress"
  created_at: string
  created_by_user_id?: string
}

const route = useRoute()
const config = useRuntimeConfig()
const apiBase = process.server ? config.apiBaseInternal : config.public.apiBase
const { authHeaders } = useAuthSession()

const itemId = computed(() => String(route.params.itemId ?? ""))
const externalOrderId = computed(() => String(route.params.externalOrderId ?? ""))

const { data, pending, error, refresh } = await useFetch<ItemFromApi>(
  () => `${apiBase}/api/item/${encodeURIComponent(itemId.value)}`,
  {
    headers: authHeaders,
    watch: [itemId, authHeaders],
    server: false
  }
)

const { data: orderData } = await useFetch<OrderFromApi>(
  () => `${apiBase}/api/order/${encodeURIComponent(externalOrderId.value)}`,
  {
    headers: authHeaders,
    watch: [externalOrderId, authHeaders],
    server: false
  }
)

const { data: issuesData, pending: issuesPending, error: issuesError, refresh: refreshIssues } = await useFetch<IssueRow[]>(
  () => `${apiBase}/api/items/${encodeURIComponent(itemId.value)}/issues`,
  {
    headers: authHeaders,
    watch: [itemId, authHeaders],
    server: false
  }
)

const item = computed(() => data.value ?? null)
const orderItems = computed(() => orderData.value?.items ?? [])
const currentItemIndex = computed(() =>
  orderItems.value.findIndex(orderItem => orderItem.item_id === itemId.value)
)
const previousItemId = computed(() =>
  currentItemIndex.value > 0 ? orderItems.value[currentItemIndex.value - 1]?.item_id ?? null : null
)
const nextItemId = computed(() =>
  currentItemIndex.value >= 0 && currentItemIndex.value < orderItems.value.length - 1
    ? orderItems.value[currentItemIndex.value + 1]?.item_id ?? null
    : null
)
const patchingStatus = ref(false)
const patchStatusError = ref("")
const issueDescription = ref("")
const creatingIssue = ref(false)
const issueCreateError = ref("")
const openIssues = computed(() => (issuesData.value ?? []).filter((issue) => issue.status !== "Resolved"))
const openIssuesForItem = computed(() =>
  openIssues.value.filter((issue) => issue.item_id === itemId.value)
)

const detailRows = computed(() => {
  if (!item.value) return []

  return [
    { label: "Item name", value: item.value.item_name },
    { label: "Item type", value: item.value.item_type_name },
    // { label: "Item description", value: "N/A" },
    // { label: "Part number", value: "N/A" },
    { label: "Color", value: item.value.color_name },
    { label: "Category", value: item.value.item_type_name },
    { label: "Condition", value: item.value.condition },
    // { label: "Quantity required", value: "N/A" },
    // { label: "Remaining stock", value: "N/A" },
    { label: "Location", value: item.value.lot_id || "N/A" },
    { label: "Inventory", value: String(item.value.color_id) },
    // { label: "Warnings", value: "N/A" },
    { label: "Remarks", value: item.value.remarks || "N/A" },
    { label: "Price", value: `${item.value.price}` }
  ]
})

async function updateItemStatus(status: string) {
  patchingStatus.value = true
  patchStatusError.value = ""

  try {
    await $fetch(`${apiBase}/order/${encodeURIComponent(externalOrderId.value)}/item/${encodeURIComponent(itemId.value)}`, {
      method: "PATCH",
      headers: authHeaders.value,
      body: { status }
    })

    await refresh()
  } catch (err: any) {
    patchStatusError.value = err?.data?.error ?? "Failed to update item status."
  } finally {
    patchingStatus.value = false
  }
}

async function createItemIssue() {
  if (!issueDescription.value.trim()) {
    issueCreateError.value = "Description is required."
    return
  }

  creatingIssue.value = true
  issueCreateError.value = ""

  try {
    await $fetch(`${apiBase}/api/orders/${encodeURIComponent(externalOrderId.value)}/issues`, {
      method: "POST",
      headers: authHeaders.value,
      body: {
        item_id: itemId.value,
        description: issueDescription.value.trim()
      }
    })
    issueDescription.value = ""
    await refreshIssues()
  } catch (err: any) {
    issueCreateError.value = err?.data?.error ?? "Failed to create issue."
  } finally {
    creatingIssue.value = false
  }
}

async function refreshAll() {
  await Promise.all([refresh(), refreshIssues()])
}

function goBackToOrder() {
  navigateTo(`/order/${encodeURIComponent(externalOrderId.value)}`)
}

function goToSiblingItem(targetItemId: string | null) {
  if (!targetItemId) return
  navigateTo(`/order/${encodeURIComponent(externalOrderId.value)}/item/${encodeURIComponent(targetItemId)}`)
}
</script>

<template>
  <section class="item-page">
    <div class="item-content">
      <h1>Item {{ itemId }}</h1>

      <p v-if="pending" class="loading">Loading...</p>
      <p v-else-if="error" class="error">Failed to load item data.</p>
      <p v-else-if="!item" class="error">Item not found.</p>

      <div v-else class="details-wrap">
        <div class="hero-row">
          <div class="summary-grid">
            <div
              v-for="row in detailRows"
              :key="row.label"
              class="summary-row"
            >
              <span class="label">{{ row.label }}:</span>
              <span class="value">{{ row.value }}</span>
            </div>
          </div>
          
        </div>

        <div class="action-grid">
          <button
            class="action-btn success"
            :disabled="patchingStatus"
            @click="updateItemStatus('Picked')"
          >
            Item picked
          </button>
          <button
            class="action-btn"
            :disabled="patchingStatus"
            @click="updateItemStatus('NotFound')"
          >
            Not found
          </button>
          <button
            class="action-btn"
            :disabled="patchingStatus"
            @click="updateItemStatus('NotEnoughItems')"
          >
            Not enough items
          </button>
          <button
            class="action-btn"
            :disabled="patchingStatus"
            @click="updateItemStatus('WarehouseIssue')"
          >
            Warehouse issue
          </button>
        </div>

        <div class="issues-panel">
          <h2>Open issues</h2>
          <p v-if="issuesPending" class="loading">Loading issues...</p>
          <p v-else-if="issuesError" class="error">Failed to load issues.</p>
          <p v-else-if="openIssuesForItem.length === 0" class="empty">No open issues for this item.</p>
          <ul v-else class="issues-list">
            <li v-for="issue in openIssuesForItem" :key="issue.id">
              <div class="issue-line">
                <span class="issue-tag">
                  {{ issue.status === 'InProgress' ? 'In progress' : 'Open' }}
                </span>
                <span class="issue-text">{{ issue.description }}</span>
              </div>
              <div class="issue-meta">
                <span>Issue {{ issue.id }}</span>
                <span>Order {{ issue.external_order_id }}</span>
                <span v-if="issue.item_id">Item {{ issue.item_id }}</span>
                <span>{{ new Date(issue.created_at).toLocaleString('en-GB') }}</span>
              </div>
            </li>
          </ul>

          <form class="issue-form" @submit.prevent="createItemIssue">
            <label class="issue-label" for="item-issue-desc">Add issue</label>
            <textarea
              id="item-issue-desc"
              v-model="issueDescription"
              rows="3"
              placeholder="Describe the issue"
            ></textarea>
            <div class="issue-actions">
              <button class="action-btn ghost-btn" type="submit" :disabled="creatingIssue">
                {{ creatingIssue ? "Creating..." : "Create issue" }}
              </button>
              <span v-if="issueCreateError" class="error">{{ issueCreateError }}</span>
            </div>
          </form>
        </div>

        <button class="refresh-btn" type="button" @click="refreshAll">
          Refresh
        </button>

        <p v-if="patchStatusError" class="error">{{ patchStatusError }}</p>

        <div class="item-nav">
          <button
            class="nav-link"
            type="button"
            :disabled="!previousItemId"
            @click="goToSiblingItem(previousItemId)"
          >
            <span class="nav-arrow">←</span>
            <span>Previous</span>
          </button>

          <button class="order-pill" type="button" @click="goBackToOrder">
            <span class="order-pill-icon">✪</span>
            <span>Back to order</span>
          </button>

          <button
            class="nav-link nav-link-right"
            type="button"
            :disabled="!nextItemId"
            @click="goToSiblingItem(nextItemId)"
          >
            <span>Next</span>
            <span class="nav-arrow">→</span>
          </button>
        </div>
      </div>
    </div>
  </section>
</template>

<style scoped>
.item-page {
  min-height: 100vh;
  
  box-sizing: border-box;
  background: #f6f6f6;
  font-family: Arial, Helvetica, sans-serif;
}

.item-content {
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
  gap: 28px;
}

.hero-row {
  display: grid;
  grid-template-columns: minmax(320px, 1fr) minmax(260px, 360px);
  gap: 32px;
  align-items: start;
}

.summary-grid {
  display: grid;
  gap: 12px;
}

.summary-row {
  display: grid;
  grid-template-columns: 150px 1fr;
  gap: 18px;
  font-size: 15px;
}

.label {
  color: #000000;
  font-weight: 400;
}

.value {
  color: #222222;
  font-weight: 600;
}

.action-grid {
  display: grid;
  gap: 16px;
}

.action-btn {
  min-height: 56px;
  border: 1px solid #bcbcbc;
  border-radius: 8px;
  background: #f6f6f6;
  color: #111111;
  font-size: 15px;
  font-weight: 600;
  cursor: pointer;
  transition: background 0.15s ease, border-color 0.15s ease, transform 0.15s ease;
}

.action-btn:hover:not(:disabled) {
  background: #fbfbfb;
  border-color: #8c8c8c;
  transform: translateY(-1px);
}

.action-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.action-btn.success {
  border-color: #9dc2a0;
}

.action-btn.warning {
  color: #d83a1a;
  border-color: #e6b1a7;
}

.item-nav {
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

.ghost-btn{
  min-height: 42px;
  border-radius: 999px;
  padding: 0 18px;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
}

.ghost-btn {
  border: 1px solid #cdcdcd;
  background: transparent;
  color: #343434;
}

.refresh-btn {
  border: none;
  background: #f58627;
  color: #ffffff;
}

.ghost-btn:hover,
.refresh-btn:hover {
  filter: brightness(0.97);
}

.issues-panel {
  display: flex;
  flex-direction: column;
  gap: 16px;
  padding: 18px 20px;
  border: 1px solid #e1e1e1;
  border-radius: 12px;
  background: #ffffff;
}

.issues-panel h2 {
  margin: 0;
  font-size: 20px;
  font-weight: 700;
  color: #222222;
}

.issues-list {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 12px;
}

.issue-line {
  display: flex;
  align-items: center;
  gap: 10px;
  font-size: 14px;
  font-weight: 600;
}

.issue-tag {
  padding: 4px 10px;
  border-radius: 999px;
  background: #ffe9da;
  color: #c05621;
  font-size: 12px;
  font-weight: 700;
}

.issue-text {
  color: #222222;
}

.issue-meta {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  font-size: 12px;
  color: #666666;
  margin-top: 4px;
}

.issue-form {
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.issue-label {
  font-size: 13px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.05em;
  color: #666666;
}

.issue-form textarea {
  width: 100%;
  border: 1px solid #dcdcdc;
  border-radius: 10px;
  padding: 10px 12px;
  font-size: 14px;
  font-family: inherit;
  resize: vertical;
}

.issue-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
}

.empty {
  color: #666666;
  font-size: 14px;
}

@media (max-width: 1500px) {
  h1 {
    font-size: 46px;
  }
}

@media (max-width: 1100px) {
  .item-page {
    padding: 40px 24px;
  }

  h1 {
    margin-bottom: 24px;
    font-size: 36px;
  }

  .hero-row {
    grid-template-columns: 1fr;
  }

  .summary-row {
    grid-template-columns: 1fr;
    gap: 4px;
  }

  .item-visual {
    min-height: 220px;
  }

  .footer-actions {
    flex-direction: column;
    align-items: stretch;
  }

  .item-nav {
    grid-template-columns: 1fr;
  }

  .nav-link,
  .nav-link-right {
    justify-self: start;
  }
}
</style>
