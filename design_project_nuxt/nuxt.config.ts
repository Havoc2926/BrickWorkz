// https://nuxt.com/docs/api/configuration/nuxt-config
export default defineNuxtConfig({
  devServer: {
    port: 3000,
  },
  routeRules: {
    '/': { redirect: '/overview' }
  },
  vite: {
    server: {
      strictPort: true,
    },
  },
  runtimeConfig: {
    apiBaseInternal: process.env.NUXT_API_BASE_INTERNAL || "http://127.0.0.1:5057",
    public: {
      apiBase: process.env.NUXT_PUBLIC_API_BASE || "http://localhost:5057",
    },
  },
})
