<script setup>
import { onMounted, ref } from "vue";
import { request } from "../composables/api.js";
import { formatPrice } from "../composables/format.js";

const summary = ref(null);
const error = ref("");

onMounted(async () => {
  try { summary.value = await request("/api/admin/ticket-summary"); }
  catch (loadError) { error.value = loadError.message; }
});
</script>

<template>
  <div class="ticket-statistics">
    <p v-if="error" class="form-error">Compteurs indisponibles : {{ error }}</p>
    <span v-else-if="!summary">Chargement des compteurs…</span>
    <template v-else>
      <article><span>Billets délivrés</span><strong>{{ summary.reserved }}</strong></article>
      <article><span>Places en attente</span><strong>{{ summary.pending }}</strong></article>
      <article><span>Entrées validées</span><strong>{{ summary.used }}</strong></article>
      <article><span>Places restantes</span><strong>{{ summary.remaining }}</strong></article>
      <article><span>Montant encaissé</span><strong>{{ formatPrice(summary.revenue) }}</strong></article>
      <article><span>Paiements à vérifier</span><strong>{{ summary.needsReview }}</strong></article>
      <article v-for="event in summary.events" :key="event.title" class="event-stat">
        <span>{{ event.title }}</span>
        <strong>{{ event.reserved }} réservé(s) · {{ event.pending }} en attente · {{ event.used }} utilisé(s) · {{ event.remaining }} restant(s)</strong>
        <small><template v-for="(category, index) in event.categories" :key="category.name"><template v-if="index"> · </template><i :style="{ '--ticket-color': category.color }"></i>{{ category.name }} : {{ category.reserved }} réservé(s), {{ category.remaining }} restant(s)</template></small>
      </article>
    </template>
  </div>
</template>
