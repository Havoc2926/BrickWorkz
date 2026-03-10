<script setup lang="ts">
definePageMeta({layout: false})

const config = useRuntimeConfig()
const apiBase = import.meta.server ? config.apiBaseInternal : config.public.apiBase

const form = reactive({
  email: '',
  password: '',
})

const loading = ref(false)
const errorMessage = ref('')

async function submitLogin(){
  errorMessage.value = ''
  loading.value = true

  try{
    const result = await $fetch<{ token: string; user: {first_name: string; role: string}}>(
        `${apiBase}/api/auth/login`,
        {
          method: 'POST',
          body: {
            email: form.email,
            password: form.password,
          },
        }
    )

    localStorage.setItem('token', result.token)
    localStorage.setItem('user', JSON.stringify(result.user))
    await navigateTo('/overview')
  } catch (err: any){
    errorMessage.value = err?.data?.error || 'Login failed. Please check Credentials'
  } finally{
    loading.value = false
  }
}
</script>

<template>
  <section class="login-page">
    <form class="login-card" @submit.prevent="submitLogin">
      <h1>Log in</h1>

      <label>
        Email
        <input v-model="form.email" type="email" required autocomplete="email" />
      </label>

      <label>
        Password
        <input v-model="form.password" type="password" required autocomplete="current-password" />
      </label>

      <p v-if="errorMessage" class="error">{{ errorMessage}}</p>

      <button type="submit" :disabled="loading">
        {{ loading ? 'Logging in...' : 'Log in'}}
      </button>
    </form>
  </section>
</template>

<style scoped>
.login-page {min-height: 100vh; display: grid; place-items: center; background: #f6f6f6; font-family: Arial, Helvetica, sans-serif;}
.login-card { width: min(420px, 92vw); background: #fff; border-radius: 12px; padding: 24px; display: grid; gap: 14px; box-shadow: 0 10px 30px rgba(0,0,0,.08); }
label { display: grid; gap: 6px; font-size: 14px;}
input { height: 40px; border: 1px solid #cfd4dc; border-radius: 8px; padding: 0 10px;}
button { height: 42px; border: 0; border-radius: 8px; background: #27426b; color: #fff; font-weight: 600; cursor: pointer;}
button:disabled { opacity: .65; cursor: not-allowed;}
.error { color: #c62828; font-size: 14px; margin: 0; }
</style>