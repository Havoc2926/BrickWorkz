<script setup lang="ts">
const route = useRoute()
const config = useRuntimeConfig()
const apiBase = process.server ? config.apiBaseInternal : config.public.apiBase

const externalOrderId = computed(() => String(route.params.externalOrderId ?? ""))

const { data, pending, error, refresh } = await useFetch(
  () => `${apiBase}/api/order/${encodeURIComponent(externalOrderId.value)}`,
  { watch: [externalOrderId] }
)

const order = computed(() => data.value ?? null)
const items = computed(() => data.value?.items ?? [])
const totalQuantity = computed(() =>
  items.value.reduce((sum: number, item: { quantity?: number }) => sum + (item.quantity ?? 0), 0)
)
</script>

<template>
  <section>
    <h1>Order {{ externalOrderId }}</h1>

    <p v-if="pending">Loading...</p>
    <p v-else-if="error">Failed to load order items.</p>

    <div v-else>
      <p>Order date: {{ order?.order_date }}</p>
      <p>Client: {{ order?.customer }}</p>
      <p>Service: {{ order?.service }}</p>
      <p>Quantity: {{ totalQuantity }}</p>

      <ul>
        <li v-for="item in items" :key="`${externalOrderId}-${item.item_id}`">
          {{ item.item_name }} ({{ item.item_id }}) x{{ item.quantity }} - {{ item.status }}
        </li>
      </ul>
    </div>

    <button @click="refresh">Refresh</button>
  </section>
</template>
