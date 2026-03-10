export default defineNuxtRouteMiddleware(() => {
  const { token, refreshSession } = useAuthSession()

  if (!import.meta.client) {
    return
  }

  refreshSession()

  if (!token.value) {
    return navigateTo("/")
  }
})
