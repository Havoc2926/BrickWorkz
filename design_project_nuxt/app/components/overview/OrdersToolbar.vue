<script setup lang="ts">
const model = defineModel<string>({ default: '' })

const emit = defineEmits<{
  filter: []
  add: []
}>()
</script>

<template>
  <div class="toolbar">
    <label class="search-wrap" aria-label="Search orders">
      <input
        v-model="model"
        type="text"
        placeholder="Search by .."
      >
      <svg viewBox="0 0 24 24" aria-hidden="true">
        <path d="M11 4a7 7 0 105.25 11.63l3.56 3.56 1.19-1.19-3.56-3.56A7 7 0 0011 4zm0 1.7a5.3 5.3 0 110 10.6 5.3 5.3 0 010-10.6z" />
      </svg>
    </label>

    <button class="filter-btn" type="button" @click="emit('filter')">
      <svg viewBox="0 0 24 24" aria-hidden="true">
        <path d="M3 5h18l-7 8v5l-4 2v-7L3 5z" />
      </svg>
      <span>Filter</span>
    </button>

    <button class="add-btn" type="button" @click="emit('add')">
      <span aria-hidden="true">+</span>
      <span>Add order</span>
    </button>
  </div>
</template>

<style scoped>
.toolbar {
  display: flex;
  align-items: center;
  gap: 24px;
  margin-bottom: 24px;
  flex-wrap: wrap;
}

.search-wrap {
  width: min(100%, 456px);
  height: 42px;
  border-radius: 999px;
  border: 1px solid #dbdbdb;
  background: #f7f7f7;
  display: flex;
  align-items: center;
  padding: 0 16px 0 20px;
  box-sizing: border-box;
}

.search-wrap:focus-within {
  border-color: #27426b;
  box-shadow: 0 0 0 3px rgba(39, 66, 107, 0.15);
}

.search-wrap input {
  width: 100%;
  border: 0;
  background: transparent;
  color: #5e5e5e;
  outline: none;
  font-size: 14px;
}

.search-wrap input::placeholder {
  color: #afafaf;
}

.search-wrap svg {
  width: 16px;
  height: 16px;
  min-width: 16px;
  fill: #2f2f2f;
}

.filter-btn {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  border: 0;
  background: transparent;
  color: #1f1f1f;
  font-size: 24px;
  font-weight: 600;
  cursor: pointer;
  padding: 4px 6px;
  border-radius: 8px;
}

.filter-btn svg {
  width: 20px;
  height: 20px;
  fill: none;
  stroke: currentColor;
  stroke-width: 2;
}

.add-btn {
  margin-left: auto;
  border: 0;
  border-radius: 10px;
  background: #f58627;
  color: #fff;
  min-height: 42px;
  padding: 0 18px;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  cursor: pointer;
  font-size: 20px;
  font-weight: 500;
}

.add-btn span:first-child {
  font-size: 28px;
  line-height: 0;
}

.filter-btn:focus-visible,
.add-btn:focus-visible {
  outline: 2px solid #27426b;
  outline-offset: 2px;
}

@media (max-width: 1280px) {
  .toolbar {
    gap: 16px;
  }

  .filter-btn {
    font-size: 16px;
  }

  .add-btn {
    min-height: 36px;
    font-size: 14px;
    padding: 0 14px;
  }

  .add-btn span:first-child {
    font-size: 20px;
  }
}

@media (max-width: 900px) {
  .search-wrap {
    width: 100%;
  }

  .add-btn {
    margin-left: 0;
  }
}

@media (max-width: 600px) {
  .toolbar {
    gap: 12px;
  }

  .filter-btn {
    font-size: 14px;
  }

  .add-btn {
    width: 100%;
    justify-content: center;
  }
}
</style>
