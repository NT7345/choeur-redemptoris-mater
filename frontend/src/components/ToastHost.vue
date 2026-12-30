<script setup>
import { toastMessage, toastVisible } from "../composables/toast.js";
</script>

<template>
  <div class="toast" :class="{ visible: toastVisible }" role="status" aria-live="polite">{{ toastMessage }}</div>
</template>
