<script setup lang="ts">
definePageMeta({ layout: false })

import logoUrl from "~/assets/brickworkz_logo.png"

const config = useRuntimeConfig()
const apiBase = import.meta.server ? config.apiBaseInternal : config.public.apiBase

const form = reactive({
  first_name: "",
  last_name: "",
  email: "",
  password: "",
  role: "Picker",
})

const loading = ref(false)
const errorMessage = ref("")
const successMessage = ref("")

async function submitRegister() {
  errorMessage.value = ""
  successMessage.value = ""

  const token = localStorage.getItem("token")
  if (!token) {
    errorMessage.value = "You must be logged in as an admin to register users."
    return
  }

  loading.value = true
  try {
    await $fetch(`${apiBase}/api/auth/register`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
      },
      body: form,
    })

    successMessage.value = "User created successfully."
    form.first_name = ""
    form.last_name = ""
    form.email = ""
    form.password = ""
    form.role = "Picker"
  } catch (err: any) {
    errorMessage.value = err?.data?.error || "Registration failed."
  } finally {
    loading.value = false
  }
}
</script>

<template>
  <section class="register-page">
    <div class="register-card">
      <div class="register-left">
        <div class="logo-row">
          <img class="brand-logo" :src="logoUrl" alt="Brickworkz logo" />
          <div class="brand-block">
            <span class="brand-name">unbrickable</span>
            <span class="brand-tagline">bricks with care</span>
          </div>
        </div>
      </div>

      <form class="register-right" @submit.prevent="submitRegister">
        <div class="form-heading">
          <h1>Create user</h1>
        </div>

        <label class="field">
          First name
          <input v-model="form.first_name" type="text" required autocomplete="given-name" />
        </label>

        <label class="field">
          Last name
          <input v-model="form.last_name" type="text" required autocomplete="family-name" />
        </label>

        <label class="field">
          Email
          <input v-model="form.email" type="email" required autocomplete="email" />
        </label>

        <label class="field">
          Password
          <input v-model="form.password" type="password" minlength="8" required autocomplete="new-password" />
        </label>

        <label class="field">
          Role
          <select v-model="form.role">
            <option value="Admin">Admin</option>
            <option value="Picker">Picker</option>
            <option value="Expediter">Expediter</option>
          </select>
        </label>

        <p v-if="errorMessage" class="error">{{ errorMessage }}</p>
        <p v-if="successMessage" class="success">{{ successMessage }}</p>

        <button type="submit" :disabled="loading">
          {{ loading ? "Creating..." : "Create user" }}
        </button>
      </form>
    </div>
  </section>
</template>

<style scoped src="~/assets/register.css"></style>
