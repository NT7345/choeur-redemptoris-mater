<script setup>
import { onMounted, ref } from "vue";
import { request } from "../composables/api.js";
import { formatDate, priceLabel } from "../composables/format.js";
import { showToast } from "../composables/toast.js";

defineOptions({ inheritAttrs: false });
defineEmits(["changed"]);

const donations = ref([]);
const loaded = ref(false);
const error = ref("");
const busy = ref("");

async function load() {
  try {
    donations.value = await request("/api/admin/donations");
    error.value = "";
  } catch (loadError) {
    error.value = loadError.message;
  } finally {
    loaded.value = true;
  }
}
onMounted(load);

function statusLabel(donation) {
  if (donation.status === "received") return "Reçu";
  return donation.type === "pledge" ? "Engagement" : "À vérifier";
}

function details(donation) {
  const method = donation.paymentMethod === "mobile-money" ? "Mobile Money"
    : donation.paymentMethod === "bank-transfer" ? "Virement bancaire" : "";
  return [
    donation.email,
    donation.phoneNumber,
    method,
    donation.transferReference ? `Référence : ${donation.transferReference}` : "",
    donation.type === "pledge" && donation.dueDate ? `Échéance : ${formatDate(donation.dueDate)}` : "",
    `Reçu le ${formatDate(donation.createdAt)}`
  ].filter(Boolean).join(" · ");
}

async function markReceived(donation) {
  if (!confirm("Avez-vous vérifié que le don a bien été reçu par le chœur ?")) return;
  busy.value = donation.id;
  try {
    await request(`/api/admin/donations/${encodeURIComponent(donation.id)}/received`, { method: "POST" });
    await load();
  } catch (actionError) {
    showToast(actionError.message);
  } finally {
    busy.value = "";
  }
}
</script>

<template>
  <div>
    <p class="dialog-intro">Demandes de dons et engagements reçus. Vérifiez le transfert sur le compte du chœur avant de marquer un don comme encaissé.</p>
    <p v-if="error" class="form-error">{{ error }}</p>
    <p v-else-if="!loaded" class="empty-state shimmer">Chargement…</p>
    <div v-else class="admin-list">
      <p v-if="!donations.length" class="empty-state">Aucun don enregistré pour le moment.</p>
      <div v-for="donation in donations" :key="donation.id" class="ticket-admin-row donation-admin-row">
        <span>{{ donation.name }} · {{ donation.type === "pledge" ? "Souscription" : "Don" }} · {{ priceLabel(donation.amount) }}<small>{{ details(donation) }}</small></span>
        <span class="donation-admin-actions">
          <strong class="ticket-status" :class="{ used: donation.status === 'received' }">{{ statusLabel(donation) }}</strong>
          <button v-if="donation.status !== 'received'" class="admin-secondary" type="button" :disabled="busy === donation.id" @click="markReceived(donation)">Marquer reçu</button>
        </span>
      </div>
    </div>
  </div>
</template>
