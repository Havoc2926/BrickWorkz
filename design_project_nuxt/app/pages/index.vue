<script setup lang="ts">
definePageMeta({layout: false})

import logoUrl from '~/assets/brickworkz_logo.png'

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
    <div class="login-card">
      <div class="login-left">
        <div class="logo-row">
          <img class="brand-logo" :src="logoUrl" alt="Brickworkz logo" />
          <div class="brand-block">
            <span class="brand-name">unbrickable</span>
            <span class="brand-tagline">bricks with care</span>
          </div>
        </div>
      </div>

      <form class="login-right" @submit.prevent="submitLogin">
        <div class="form-heading">
          <h1>Log in</h1>
        </div>

        <label class="field">
          Email
          <input v-model="form.email" type="email" required autocomplete="email" />
        </label>

        <label class="field">
          Password
          <input v-model="form.password" type="password" required autocomplete="current-password" />
        </label>

        <p v-if="errorMessage" class="error">{{ errorMessage }}</p>

        <button type="submit" :disabled="loading">
          {{ loading ? 'Logging in...' : 'Log in' }}
        </button>
      </form>
    </div>
  </section>
</template>

<style scoped src="~/assets/login.css"></style>
