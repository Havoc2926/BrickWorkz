<script setup lang="ts">
// API contract for the item detail endpoint: GET /api/item/{itemId}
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

const route = useRoute()
const config = useRuntimeConfig()
const apiBase = process.server ? config.apiBaseInternal : config.public.apiBase

// itemId is read from the nested route: /order/[externalOrderId]/item/[itemId]
const itemId = computed(() => String(route.params.itemId ?? ""))

// Fetch item details for the current route param.
// The request automatically re-runs whenever itemId changes.
const { data, pending, error, refresh } = await useFetch<ItemFromApi>(
  () => `${apiBase}/api/item/${encodeURIComponent(itemId.value)}`,
  { watch: [itemId] }
)

// Normalized value for template use.
const item = computed(() => data.value ?? null)
</script>

<template>
  <section>
    <h1>Item {{ itemId }}</h1>

    <!-- Basic async states: loading, request error, empty response -->
    <p v-if="pending">Loading...</p>
    <p v-else-if="error">Failed to load item data.</p>
    <p v-else-if="!item">Item not found.</p>

    <!-- Render full item details once data is available -->
    <div v-else>
      <p><strong>Item ID:</strong> {{ item.item_id }}</p>
      <p><strong>Item Name:</strong> {{ item.item_name }}</p>
      <p><strong>Item Type ID:</strong> {{ item.item_type_id }}</p>
      <p><strong>Item Type Name:</strong> {{ item.item_type_name }}</p>
      <p><strong>Color ID:</strong> {{ item.color_id }}</p>
      <p><strong>Color Name:</strong> {{ item.color_name }}</p>
      <p><strong>Condition:</strong> {{ item.condition }}</p>
      <p><strong>Lot ID:</strong> {{ item.lot_id }}</p>
      <p><strong>Price:</strong> {{ item.price }}</p>
      <p><strong>Remarks:</strong> {{ item.remarks || "N/A" }}</p>

      <!-- Manual refetch in case backend data changed -->
      <button @click="refresh">Refresh</button>
    </div>
  </section>
</template>
