<script setup>
import { watch } from "vue";
import { useRouter } from "vue-router";
import { t } from "../composables/i18n.js";
import { contentLoaded, nextEvent } from "../composables/content.js";

// Lien court /concert : ouvre l'événement épinglé (ou le prochain concert).
// /concert/billets ouvre directement la billetterie.
const props = defineProps({ tickets: { type: Boolean, default: false } });
const router = useRouter();

watch(contentLoaded, loaded => {
  if (!loaded) return;
  if (!nextEvent.value) {
    router.replace("/evenements");
    return;
  }
  router.replace({ path: `/evenements/${encodeURIComponent(nextEvent.value.id)}`, hash: props.tickets ? "#billets" : "" });
}, { immediate: true });
</script>

<template>
  <div class="page">
    <section class="section"><p class="empty-state shimmer">{{ t("Ouverture du concert…", "Opening the concert…") }}</p></section>
  </div>
</template>
