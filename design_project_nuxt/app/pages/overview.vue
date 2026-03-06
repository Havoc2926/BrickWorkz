<script setup lang="ts">
const config = useRuntimeConfig()
const apiBase = process.server ? config.apiBaseInternal : config.public.apiBase

const { data, pending, error, refresh } = await useFetch(
  `${apiBase}/api/order`
)

const orders = computed(() => data.value?.orders ?? [])
const orderUrl = (externalOrderId: string) => `/order/${encodeURIComponent(externalOrderId)}`
</script>

<template>
  <section>
    <h1>Orders Overview</h1>
    
    <p v-if="pending">Loading...</p>
    <p v-else-if="error">Failed to load orders.</p>

    <div v-else>
      <article v-for="order in orders" :key="order.external_order_id" style="margin-bottom: 1.5rem;">
        <h3>
          <NuxtLink :to="orderUrl(order.external_order_id)">
            {{ order.external_order_id }} - {{ order.customer }}
          </NuxtLink>
        </h3>
        <p>{{ order.service }} | {{ order.order_date }} | {{ order.currency }} {{ order.grand_total }}</p>

        <ul>
          <li v-for="item in order.items" :key="`${order.external_order_id}-${item.item_id}`">
            {{ item.item_name }} ({{ item.item_id }}) x{{ item.quantity }} - {{ item.status }}
          </li>
        </ul>
      </article>
    </div>

    <button @click="refresh">Refresh</button>
  </section>
</template>
