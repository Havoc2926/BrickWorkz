<script setup lang="ts">
interface Props {
  label: string
  tone: 'high' | 'medium' | 'low' | 'completed' | 'picking' | 'open'
  icon?: 'check' | 'picking' | 'open'
}

const props = defineProps<Props>()
</script>

<template>
  <span class="pill" :class="`tone-${props.tone}`">
    <svg v-if="props.icon === 'check'" viewBox="0 0 24 24" aria-hidden="true">
      <path d="M9.5 16.2l-3.7-3.7-1.4 1.4 5.1 5.1L20 8.5l-1.4-1.4-9.1 9.1z" />
    </svg>
    <svg v-else-if="props.icon === 'picking'" viewBox="0 0 24 24" aria-hidden="true">
      <path d="M4 11h8L8.9 7.9l1.4-1.4 5.5 5.5-5.5 5.5-1.4-1.4L12 13H4v-2zm8-3h8v2h-8V8zm3 6h5v2h-5v-2z" />
    </svg>
    <svg v-else-if="props.icon === 'open'" viewBox="0 0 24 24" aria-hidden="true">
      <path d="M5.5 5h13A1.5 1.5 0 0120 6.5v11a1.5 1.5 0 01-1.5 1.5h-13A1.5 1.5 0 014 17.5v-11A1.5 1.5 0 015.5 5zm.5 2v10h12V7H6zm1 1h4v6H7V8zm6 0h4v6h-4V8z" />
    </svg>
    {{ props.label }}
  </span>
</template>

<style scoped>
.pill {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 30px;
  padding: 0 12px;
  border-radius: 8px;
  color: #fff;
  font-size: 18px;
  font-weight: 500;
  letter-spacing: 0.01em;
  white-space: nowrap;
}

.pill svg {
  width: 14px;
  height: 14px;
  flex: 0 0 14px;
  fill: currentColor;
}

.tone-high {
  background: #ff2b23;
}

.tone-medium {
  background: #f6ab3a;
}

.tone-low {
  background: #efd37a;
  color: #f6f6f6;
}

.tone-completed {
  background: #1db060;
}

.tone-picking {
  background: #38afe2;
}

.tone-open {
  background: #9b3de7;
}

@media (max-width: 1280px) {
  .pill {
    min-height: 24px;
    padding: 0 10px;
    font-size: 14px;
  }

  .pill svg {
    width: 12px;
    height: 12px;
    flex-basis: 12px;
  }
}
</style>
