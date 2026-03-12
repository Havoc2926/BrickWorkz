<script setup lang="ts">
definePageMeta({ layout: false })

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
    <form class="register-card" @submit.prevent="submitRegister">
      <h1>Create user</h1>

      <label>
        First name
        <input v-model="form.first_name" type="text" required autocomplete="given-name" />
      </label>

      <label>
        Last name
        <input v-model="form.last_name" type="text" required autocomplete="family-name" />
      </label>

      <label>
        Email
        <input v-model="form.email" type="email" required autocomplete="email" />
      </label>

      <label>
        Password
        <input v-model="form.password" type="password" minlength="8" required autocomplete="new-password" />
      </label>

      <label>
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
  </section>
</template>

<style scoped>
.register-page {
  min-height: 100vh;
  display: grid;
  place-items: center;
  background: #f6f6f6;
  font-family: Arial, Helvetica, sans-serif;
}

.register-card {
  width: min(460px, 92vw);
  background: #fff;
  border-radius: 12px;
  padding: 24px;
  display: grid;
  gap: 14px;
  box-shadow: 0 10px 30px rgba(0, 0, 0, 0.08);
}

label {
  display: grid;
  gap: 6px;
  font-size: 14px;
}

input,
select {
  height: 40px;
  border: 1px solid #cfd4dc;
  border-radius: 8px;
  padding: 0 10px;
}

button {
  height: 42px;
  border: 0;
  border-radius: 8px;
  background: #27426b;
  color: #fff;
  font-weight: 600;
  cursor: pointer;
}

button:disabled {
  opacity: 0.65;
  cursor: not-allowed;
}

.error {
  color: #c62828;
  margin: 0;
}

.success {
  color: #2e7d32;
  margin: 0;
}

@media (max-width: 900px) {
  .register-page {
    padding: 20px;
    box-sizing: border-box;
  }

  .register-card {
    width: min(420px, 100%);
    text-align: center;
    justify-items: center;
    padding: 20px;
  }

  .register-card label {
    width: 100%;
    text-align: left;
  }

  .register-card input,
  .register-card select,
  .register-card button {
    width: 100%;
  }
}
</style>
