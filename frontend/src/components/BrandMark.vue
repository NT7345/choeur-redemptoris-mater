<script setup>
import { computed } from "vue";
import { site } from "../composables/content.js";
import { safeImageUrl } from "../composables/format.js";

const logo = computed(() => (site.logoUrl && safeImageUrl(site.logoUrl) ? site.logoUrl : ""));
</script>

<template>
  <img v-if="logo" class="brand-logo" :src="logo" alt="" />
  <span v-else class="brand-mark" aria-hidden="true">RM</span>
</template>
