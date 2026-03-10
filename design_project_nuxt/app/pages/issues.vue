<script setup lang="ts">
const config = useRuntimeConfig()
const apiBase = import.meta.server ? config.apiBaseInternal : config.public.apiBase

const statusFilter = ref("")
const loading = ref(false)
const errorMessage = ref("")
//totest
interface IssueRow {
  id: string
  external_order_id: string
  item_id?: string | null
  description: string
  status: "Open" | "Resolved" | "InProgress"
  created_at: string
  created_by_user_id?: string
}

const issues = ref<IssueRow[]>([])
const statusEdits = ref<Record<string, IssueRow["status"]>>({})

const STATUS_OPTIONS: IssueRow["status"][] = ["Open", "InProgress", "Resolved"]

async function fetchIssues() {
  errorMessage.value = ""
  loading.value = true

  const token = localStorage.getItem("token")
  if (!token) {
    errorMessage.value = "You must be logged in to view issues."
    loading.value = false
    return
  }

  try {
    const query = statusFilter.value ? `?status=${encodeURIComponent(statusFilter.value)}` : ""
    const result = await $fetch<IssueRow[]>(`${apiBase}/api/issues${query}`, {
      headers: {
        Authorization: `Bearer ${token}`,
      },
    })

    issues.value = result
    statusEdits.value = Object.fromEntries(result.map((i) => [i.id, i.status]))
  } catch (err: any) {
    errorMessage.value = err?.data?.error || "Failed to load issues."
  } finally {
    loading.value = false
  }
}

async function updateStatus(issue: IssueRow) {
  const token = localStorage.getItem("token")
  if (!token) {
    errorMessage.value = "You must be logged in to update issues."
    return
  }

  const nextStatus = statusEdits.value[issue.id]
  try {
    await $fetch(`${apiBase}/api/orders/${encodeURIComponent(issue.external_order_id)}/issues/${encodeURIComponent(issue.id)}/status`, {
      method: "PATCH",
      headers: {
        Authorization: `Bearer ${token}`,
      },
      body: {
        status: nextStatus,
      },
    })

    await fetchIssues()
  } catch (err: any) {
    errorMessage.value = err?.data?.error || "Failed to update issue status."
  }
}

onMounted(fetchIssues)
</script>

<template>
  <section class="issues-page">
    <div class="issues-header">
      <div>
        <h1>Issues</h1>
        <p>Manage order issues and update their status.</p>
      </div>
      <div class="issues-controls">
        <label>
          Status
          <select v-model="statusFilter" @change="fetchIssues">
            <option value="">All</option>
            <option value="Open">Open</option>
            <option value="InProgress">In progress</option>
            <option value="Resolved">Resolved</option>
          </select>
        </label>
        <button type="button" @click="fetchIssues" :disabled="loading">Refresh</button>
      </div>
    </div>

    <p v-if="loading" class="status">Loading issues...</p>
    <p v-else-if="errorMessage" class="status error">{{ errorMessage }}</p>

    <div v-else class="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Issue ID</th>
            <th>Order</th>
            <th>Item</th>
            <th>Description</th>
            <th>Status</th>
            <th>Created</th>
            <th>Action</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="issue in issues" :key="issue.id">
            <td>{{ issue.id }}</td>
            <td>{{ issue.external_order_id }}</td>
            <td>{{ issue.item_id || "-" }}</td>
            <td class="desc">{{ issue.description }}</td>
            <td>
              <select v-model="statusEdits[issue.id]">
                <option v-for="opt in STATUS_OPTIONS" :key="opt" :value="opt">
                  {{ opt }}
                </option>
              </select>
            </td>
            <td>{{ new Date(issue.created_at).toLocaleString() }}</td>
            <td>
              <button type="button" class="update-btn" @click="updateStatus(issue)">Update</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </section>
</template>

<style scoped src="~/assets/issues.css"></style>
