<script setup lang="ts">
onMounted(() => {
  document.documentElement.classList.add('nuxt-ready')
})
</script>

<template>
 <NuxtLayout>
    <NuxtPage />
  </NuxtLayout>

</template>

<style>
html {
  background: #f6f6f6;
}

html:not(.nuxt-ready) body {
  opacity: 0;
}

html.nuxt-ready body {
  opacity: 1;
  transition: opacity 0.1s linear;
}

/* Prevent first-paint purple/visited-link flash before component CSS loads */
a,
a:visited,
a:hover,
a:active {
  color: inherit;
  text-decoration: none;
}

/* Prevent oversized SVG defaults during first paint */
svg {
  vertical-align: middle;
}
</style>
