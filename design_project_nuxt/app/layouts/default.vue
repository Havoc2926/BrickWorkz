<script setup lang="ts">
const route = useRoute()
const sidebarCollapsed = ref(false)
const userRole = ref<string | null>(null)

onMounted(() => {
  try {
    const raw = localStorage.getItem("user")
    if (raw) {
      const parsed = JSON.parse(raw)
      userRole.value = parsed?.role ?? null
    }
  } catch {
    userRole.value = null
  }
})

const isAdmin = computed(() => userRole.value === "Admin")

function logout() {
  localStorage.removeItem("token")
  localStorage.removeItem("user")
  sessionStorage.clear()
  navigateTo("/")
}
</script>

<template>
  <div class="app-root" :class="{ 'sidebar-collapsed': sidebarCollapsed }">
    <aside class="sidebar">
      <div class="sidebar-header">
        <div class="logo">
          <span class="logo-main">unbrickable</span>
          <span class="logo-sub">bricks with care</span>
        </div>
        <button
          type="button"
          class="collapse-btn"
          aria-label="Toggle sidebar"
          @click="sidebarCollapsed = !sidebarCollapsed"
        >
          <svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true">
            <!-- Left arrow when expanded (collapse), right when collapsed (expand) -->
            <path v-if="!sidebarCollapsed" d="M15.41 7.41L14 6l-6 6 6 6 1.41-1.41L10.83 12l4.58-4.59z" fill="currentColor" />
            <path v-else d="M8.59 16.59L10 18l6-6-6-6-1.41 1.41L13.17 12l-4.58 4.59z" fill="currentColor" />
          </svg>
        </button>
      </div>

      <nav class="sidebar-nav">
        <NuxtLink to="/overview" class="nav-item" style="color:#ffffff;text-decoration:none;" :class="{ active: route.path === '/overview' }">
          <svg class="nav-icon nav-icon-star" width="18" height="18" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M12 2l2.4 7.4h7.6l-6 4.6 2.3 7-6.3-4.6-6.3 4.6 2.3-7-6-4.6h7.6L12 2z" stroke="#ffffff" stroke-width="1.5" fill="none" stroke-linejoin="round" />
          </svg>
          <span class="nav-label">Orders overview</span>
        </NuxtLink>
        <NuxtLink to="/order-history" class="nav-item" style="color:#ffffff;text-decoration:none;" :class="{ active: route.path === '/order-history' }">
          <svg class="nav-icon nav-icon-star" width="18" height="18" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M12 2l2.4 7.4h7.6l-6 4.6 2.3 7-6.3-4.6-6.3 4.6 2.3-7-6-4.6h7.6L12 2z" stroke="#ffffff" stroke-width="1.5" fill="none" stroke-linejoin="round" />
          </svg>
          <span class="nav-label">Order history</span>
        </NuxtLink>
        <NuxtLink to="/my-orders" class="nav-item" style="color:#ffffff;text-decoration:none;" :class="{ active: route.path === '/my-orders' }">
          <svg class="nav-icon nav-icon-star" width="18" height="18" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M12 2l2.4 7.4h7.6l-6 4.6 2.3 7-6.3-4.6-6.3 4.6 2.3-7-6-4.6h7.6L12 2z" stroke="#ffffff" stroke-width="1.5" fill="none" stroke-linejoin="round" />
          </svg>
          <span class="nav-label">My orders</span>
        </NuxtLink>
        <NuxtLink v-if="isAdmin" to="/register" class="nav-item" style="color:#ffffff;text-decoration:none;" :class="{ active: route.path === '/register' }">
          <svg class="nav-icon nav-icon-star" width="18" height="18" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M12 2l2.4 7.4h7.6l-6 4.6 2.3 7-6.3-4.6-6.3 4.6 2.3-7-6-4.6h7.6L12 2z" stroke="#ffffff" stroke-width="1.5" fill="none" stroke-linejoin="round" />
          </svg>
          <span class="nav-label">Register user</span>
        </NuxtLink>
      </nav>

      <div class="sidebar-footer">
        <div class="user-avatar" aria-hidden="true" />
        <span class="user-name">Ana Smith</span>
      </div>
    </aside>

    <main class="main-content">
      <div class="top-bar">
        <button type="button" class="logout-btn" @click="logout">Logout</button>
      </div>
      <slot />
    </main>
  </div>
</template>

<style scoped>
.app-root {
  display: flex;
  min-height: 100vh;
  font-family: Arial, Helvetica, sans-serif;
}

.sidebar {
  --sidebar-width: 260px;
  width: 260px;
  min-width: 260px;
  background: #27426b;
  color: #fff;
  display: flex;
  flex-direction: column;
  flex-shrink: 0;
  transition: width 0.2s, min-width 0.2s;
  padding-bottom: 96px;
  box-sizing: border-box;
}

.app-root.sidebar-collapsed .sidebar {
  --sidebar-width: 72px;
  width: 72px;
  min-width: 72px;
}

.sidebar-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 8px;
  padding: 24px 20px 20px;
  border-bottom: 1px solid rgba(255, 255, 255, 0.12);
}

.logo {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.logo-main {
  font-size: 20px;
  font-weight: 700;
  line-height: 1;
  letter-spacing: -0.02em;
  color: #fff;
  text-transform: lowercase;
}

.logo-sub {
  font-size: 12px;
  font-weight: 600;
  color: #f39f3f;
  margin-top: 2px;
  text-transform: lowercase;
}

.collapse-btn {
  flex-shrink: 0;
  width: 32px;
  height: 32px;
  border: 0;
  background: transparent;
  color: rgba(255, 255, 255, 0.9);
  cursor: pointer;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 6px;
}

.collapse-btn:hover {
  background: rgba(255, 255, 255, 0.1);
  color: #fff;
}

.collapse-btn:focus-visible {
  outline: 2px solid rgba(255, 255, 255, 0.6);
  outline-offset: 2px;
}

.collapse-btn svg {
  width: 18px;
  height: 18px;
}

.sidebar-nav {
  flex: 1;
  padding: 20px 0;
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.nav-item {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 10px 20px;
  color: rgba(255, 255, 255, 0.85);
  text-decoration: none;
  font-size: 16px;
  font-weight: 500;
  transition: background 0.15s, color 0.15s;
}

.nav-item:hover {
  background: rgba(255, 255, 255, 0.08);
  color: #fff;
}

.nav-item.active {
  color: #fff;
  background: rgba(255, 255, 255, 0.14);
}

.nav-item:focus-visible {
  outline: 2px solid rgba(255, 255, 255, 0.65);
  outline-offset: -2px;
}

.nav-icon {
  width: 18px;
  height: 18px;
  min-width: 18px;
  min-height: 18px;
  flex-shrink: 0;
}

.sidebar-collapsed .nav-label {
  display: none;
}

.sidebar-collapsed .nav-item {
  justify-content: center;
  padding: 12px;
}

.sidebar-footer {
  position: fixed;
  left: 20px;
  bottom: 20px;
  width: calc(var(--sidebar-width) - 40px);
  padding: 12px 14px;
  border-radius: 14px;
  border: 1px solid rgba(255, 255, 255, 0.16);
  background: #27426b;
  box-shadow: 0 12px 24px rgba(10, 22, 44, 0.3);
  display: flex;
  align-items: center;
  gap: 10px;
  z-index: 2;
}

.logout-btn {
  margin-left: auto;
  height: 32px;
  padding: 0 12px;
  border: 1px solid rgba(255, 255, 255, 0.5);
  border-radius: 6px;
  background: transparent;
  color: #fff;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: background 0.15s ease, color 0.15s ease, border-color 0.15s ease;
}

.logout-btn:hover {
  background: rgba(255, 255, 255, 0.12);
  border-color: #fff;
}

.logout-btn:focus-visible {
  outline: 2px solid rgba(255, 255, 255, 0.65);
  outline-offset: 2px;
}

.user-avatar {
  width: 56px;
  height: 56px;
  min-width: 56px;
  min-height: 56px;
  border-radius: 50%;
  background: rgba(255, 255, 255, 0.25);
  flex-shrink: 0;
}

.user-name {
  font-size: 18px;
  font-weight: 500;
  color: #fff;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.sidebar-collapsed .user-name {
  display: none;
}

.main-content {
  flex: 1;
  min-width: 0;
  background: #f6f6f6;
  overflow: auto;
}

.top-bar {
  display: flex;
  justify-content: flex-end;
  align-items: center;
  padding: 16px 24px 0;
}

.main-content .logout-btn {
  border-color: rgba(39, 66, 107, 0.5);
  color: #27426b;
}

.main-content .logout-btn:hover {
  background: rgba(39, 66, 107, 0.08);
  border-color: #27426b;
}


@media (max-width: 1440px) {
  .logo-main {
    font-size: 18px;
  }

  .nav-item {
    font-size: 15px;
  }

  .user-name {
    font-size: 16px;
  }
}

@media (max-width: 1100px) {
  .sidebar {
    width: 220px;
    min-width: 220px;
  }

  .logo-main {
    font-size: 17px;
  }

  .nav-item {
    font-size: 14px;
  }

  .user-name {
    font-size: 14px;
  }
}

@media (max-width: 900px) {
  .app-root {
    flex-direction: column;
  }

  .sidebar {
    width: 100%;
    min-width: 0;
    padding-bottom: 0;
  }

  .app-root.sidebar-collapsed .sidebar {
    width: 100%;
    min-width: 0;
  }

  .sidebar-header {
    padding: 16px;
    align-items: center;
  }

  .collapse-btn {
    display: none;
  }

  .sidebar-nav {
    flex-direction: row;
    gap: 8px;
    padding: 10px 12px 14px;
    overflow-x: auto;
    scrollbar-width: thin;
  }

  .nav-item {
    flex: 0 0 auto;
    padding: 8px 12px;
    font-size: 13px;
    border-radius: 999px;
    background: rgba(255, 255, 255, 0.06);
  }

  .nav-item.active {
    background: rgba(255, 255, 255, 0.18);
  }

  .sidebar-collapsed .nav-label {
    display: inline;
  }

  .sidebar-collapsed .nav-item {
    justify-content: flex-start;
    padding: 8px 12px;
  }

  .sidebar-footer {
    position: static;
    width: auto;
    border-radius: 0;
    box-shadow: none;
    border: none;
    padding: 12px 16px 16px;
  }

  .user-avatar {
    width: 40px;
    height: 40px;
    min-width: 40px;
    min-height: 40px;
  }

  .user-name {
    font-size: 14px;
  }

  .main-content {
    overflow-x: hidden;
  }

  .top-bar {
    padding: 12px 16px 0;
  }
}

@media (max-width: 600px) {
  .logo-main {
    font-size: 16px;
  }

  .logo-sub {
    font-size: 10px;
  }

  .nav-item {
    font-size: 12px;
  }

  .sidebar-footer {
    display: none;
  }
}
</style>
