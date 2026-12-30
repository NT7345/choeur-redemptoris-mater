<script setup>
import { onMounted, ref } from "vue";
import { request } from "../composables/api.js";
import { loadContent, now } from "../composables/content.js";
import { formatDate, priceLabel } from "../composables/format.js";
import { showToast } from "../composables/toast.js";

defineOptions({ inheritAttrs: false });
const emit = defineEmits(["changed"]);

const tickets = ref([]);
const reservations = ref([]);
const providerName = reservation => (reservation.paymentProvider === "pawapay" ? "pawaPay" : "Relworx");
const loaded = ref(false);
const error = ref("");
const busy = ref("");

async function load() {
  try {
    [tickets.value, reservations.value] = await Promise.all([
      request("/api/admin/tickets"),
      request("/api/admin/payment-reservations")
    ]);
    error.value = "";
  } catch (loadError) {
    error.value = loadError.message;
  } finally {
    loaded.value = true;
  }
}
onMounted(load);

const canRelease = reservation => reservation.status !== "paid_needs_review" && now.value >= new Date(reservation.reviewAfter).getTime();
const minutesLeft = reservation => Math.max(1, Math.ceil((new Date(reservation.reviewAfter).getTime() - now.value) / 60000));

async function act(reservation, action, question) {
  if (!confirm(question)) return;
  busy.value = reservation.id;
  try {
    await request(`/api/admin/payment-reservations/${encodeURIComponent(reservation.id)}/${action}`, { method: "POST" });
    await loadContent();
    await load();
    emit("changed");
  } catch (actionError) {
    showToast(actionError.message);
  } finally {
    busy.value = "";
  }
}
</script>

<template>
  <div>
    <p v-if="error" class="form-error">{{ error }}</p>
    <p v-else-if="!loaded" class="empty-state shimmer">Chargement…</p>
    <template v-else>
      <p class="dialog-intro">{{ tickets.length }} billet(s) délivré(s). Les billets payants ne sont créés qu’après confirmation du paiement ; les places en attente ne sont pas automatiquement libérées. Un rappel e-mail est envoyé environ six heures avant chaque concert.</p>
      <template v-if="reservations.length">
        <h3>Réservations Mobile Money en attente ou à vérifier</h3>
        <div class="admin-list">
          <div v-for="reservation in reservations" :key="reservation.id" class="ticket-admin-row">
            <span>{{ reservation.name }} · {{ reservation.eventTitle }}
              <small>{{ reservation.email }} · {{ reservation.phoneNumber }} · {{ reservation.categoryName }} · {{ reservation.quantity }} billet(s) · {{ priceLabel(reservation.amount) }} · {{ providerName(reservation) }} ·
                {{ reservation.status === "paid_needs_review" ? (reservation.failureReason || "Paiement à vérifier manuellement.") : `En attente depuis ${formatDate(reservation.createdAt)}` }}</small></span>
            <button v-if="reservation.status === 'paid_needs_review'" class="admin-secondary" type="button" :disabled="busy === reservation.id"
              @click="act(reservation, 'issue', `Avez-vous vérifié dans le tableau de bord ${providerName(reservation)} que le paiement est effectivement encaissé ? Les billets seront émis immédiatement.`)">Confirmer et émettre</button>
            <button v-else class="admin-secondary" type="button" :disabled="!canRelease(reservation) || busy === reservation.id"
              @click="act(reservation, 'release', `Avez-vous vérifié le statut de la transaction auprès de ${providerName(reservation)} avant de libérer ces places ?`)">{{ canRelease(reservation) ? "Libérer les places" : `Attendre ${minutesLeft(reservation)} min` }}</button>
          </div>
        </div>
      </template>
      <h3>Billets délivrés</h3>
      <div class="admin-list">
        <p v-if="!tickets.length" class="empty-state">Aucun billet délivré pour le moment.</p>
        <div v-for="ticket in tickets" :key="ticket.code" class="ticket-admin-row">
          <span>{{ ticket.name }} · {{ ticket.eventTitle }}<small>{{ ticket.email }} · {{ ticket.categoryName }} · {{ priceLabel(ticket.price) }} · {{ ticket.code }}{{ ticket.reminderSentAt ? " · Rappel envoyé" : "" }}</small></span>
          <strong class="ticket-status" :class="{ used: ticket.isUsed }">{{ ticket.isUsed ? "Utilisé" : "À valider" }}</strong>
        </div>
      </div>
    </template>
  </div>
</template>
