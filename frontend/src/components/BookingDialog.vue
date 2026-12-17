<script setup>
import { computed, nextTick, reactive, ref, watch } from "vue";
import { t } from "../composables/i18n.js";
import { site, whatsappUrl } from "../composables/content.js";
import { request } from "../composables/api.js";
import { booking } from "../composables/booking.js";
import { formatDate, googleMapsDirections, priceLabel, safeImageUrl } from "../composables/format.js";

const dialog = ref(null);
// view : "form" | "unavailable" | "pending" | "confirmation" | "outcome"
const state = reactive({ view: "form", event: null, tickets: [], emailSent: false, paid: false, amount: "", currency: "USD", reservationId: "", reviewing: false, statusMessage: "", outcome: null });
const form = reactive({ categoryId: "", name: "", email: "", phoneNumber: "", quantity: 1 });
const error = ref("");
const submitting = ref(false);
let polling = false;

const categories = computed(() => state.event?.categories || []);
const selectedCategory = computed(() => categories.value.find(category => category.id === form.categoryId));
const remainingFor = category => category.remaining ?? category.capacity;
const isUnavailable = category => remainingFor(category) === 0 || (category.price > 0 && !site.paymentsEnabled);
const needsPhone = computed(() => Boolean(selectedCategory.value && selectedCategory.value.price > 0));
// Opérateur reconnu d'après le numéro (mêmes préfixes que le serveur pour pawaPay).
const phoneOperator = computed(() => {
  let digits = form.phoneNumber.replace(/\D/g, "");
  if (digits.startsWith("243")) digits = digits.slice(3);
  else if (digits.startsWith("0")) digits = digits.slice(1);
  if (digits.length < 2) return null;
  const prefix = digits.slice(0, 2);
  if (["97", "98", "99"].includes(prefix)) return { name: "Airtel Money", key: "airtel" };
  if (["80", "84", "85", "89"].includes(prefix)) return { name: "Orange Money", key: "orange" };
  if (["81", "82", "83"].includes(prefix)) return { name: "M-Pesa", key: "mpesa" };
  return { name: "", key: "unknown" };
});
const maxQuantity = computed(() => Math.min(8, selectedCategory.value ? remainingFor(selectedCategory.value) : 8));

watch(() => form.categoryId, () => {
  if (form.quantity > maxQuantity.value) form.quantity = Math.max(1, maxQuantity.value);
});

watch(() => booking.requestId, () => open());

function showDialog() {
  booking.open = true;
  if (!dialog.value.open) dialog.value.showModal();
}

function open() {
  error.value = "";
  submitting.value = false;
  const reservationId = sessionStorage.getItem("choir-payment-reservation");
  const accessToken = sessionStorage.getItem("choir-payment-token");
  if (reservationId && accessToken) {
    showPending("", "USD", reservationId);
    showDialog();
    poll(reservationId, accessToken);
    return;
  }
  if (booking.resume) return;
  const event = site.events.find(item => item.id === booking.eventId);
  if (!event) return;
  state.event = event;
  const selectable = (event.categories || []).filter(category => !isUnavailable(category));
  state.view = selectable.length ? "form" : "unavailable";
  Object.assign(form, { categoryId: selectable[0]?.id || "", name: "", email: "", phoneNumber: "", quantity: 1 });
  showDialog();
}

function close() {
  dialog.value?.close();
}

function onClosed() {
  booking.open = false;
}

function showPending(amount, currency, reservationId, reviewing = false) {
  Object.assign(state, { view: "pending", amount, currency, reservationId, reviewing, statusMessage: "" });
}

function clearPendingPayment() {
  sessionStorage.removeItem("choir-payment-reservation");
  sessionStorage.removeItem("choir-payment-token");
}

async function submit() {
  submitting.value = true;
  error.value = "";
  try {
    const result = await request("/api/tickets", {
      method: "POST",
      body: JSON.stringify({
        eventId: state.event.id,
        categoryId: form.categoryId,
        name: form.name,
        email: form.email,
        phoneNumber: needsPhone.value ? form.phoneNumber : "",
        quantity: Number(form.quantity)
      })
    });
    if (result.status === "pending") {
      sessionStorage.setItem("choir-payment-reservation", result.reservationId);
      sessionStorage.setItem("choir-payment-token", result.accessToken);
      showPending(result.amount, result.currency, result.reservationId);
      poll(result.reservationId, result.accessToken);
    } else {
      Object.assign(state, { view: "confirmation", tickets: result.tickets, emailSent: result.emailSent, paid: false });
    }
  } catch (requestError) {
    error.value = requestError.message;
  } finally {
    submitting.value = false;
  }
}

async function poll(reservationId, accessToken) {
  if (polling) return;
  polling = true;
  try {
    while (booking.open) {
      await new Promise(resolve => setTimeout(resolve, 4000));
      if (!booking.open) break;
      const status = await request(`/api/payments/${encodeURIComponent(reservationId)}`, { headers: { "X-Payment-Token": accessToken } });
      if (status.status === "complete") {
        clearPendingPayment();
        Object.assign(state, { view: "confirmation", tickets: status.tickets, emailSent: status.emailSent, paid: true });
        break;
      }
      if (["failed", "released", "paid_needs_review"].includes(status.status)) {
        clearPendingPayment();
        Object.assign(state, { view: "outcome", outcome: status });
        break;
      }
      if (status.requiresAdminReview) showPending(status.amount, status.currency, reservationId, true);
    }
  } catch (pollError) {
    state.statusMessage = `${t("Impossible de vérifier le paiement pour le moment. La réservation reste protégée ; réessayez en laissant cette fenêtre ouverte.", "Payment status could not be checked. Your reservation remains protected; retry while keeping this window open.")} ${pollError.message}`;
  } finally {
    polling = false;
  }
}

function categoryLabel(category) {
  const remaining = remainingFor(category);
  let label = `${category.name} — ${priceLabel(category.price)}`;
  label += remaining ? ` (${remaining} ${t("places", "seats")})` : ` · ${t("complet", "sold out")}`;
  if (category.price > 0 && !site.paymentsEnabled) label += ` · ${t("paiement bientôt disponible", "payment not yet available")}`;
  return label;
}

function print() { window.print(); }
</script>

<template>
  <dialog ref="dialog" class="dialog booking-dialog" @close="onClosed">
    <div class="dialog-close-form"><button class="icon-close" type="button" :aria-label="t('Fermer', 'Close')" @click="close">×</button></div>
    <Transition name="slide-fade" mode="out-in">
      <div v-if="state.view === 'unavailable'" key="unavailable">
        <div class="section-label"><span>{{ t("Réservation", "Booking") }}</span></div>
        <h2>{{ state.event?.title }}</h2>
        <p class="dialog-intro">{{ t("Aucune catégorie n’est actuellement réservable. La billetterie payante n’est pas encore activée ou les places sont épuisées.", "No ticket category is currently available. Paid ticketing is not enabled yet or seats are sold out.") }}</p>
      </div>

      <div v-else-if="state.view === 'form' && state.event" key="form">
        <div class="section-label"><span>{{ t("Réservation", "Booking") }}</span></div>
        <h2>{{ state.event.title }}</h2>
        <img v-if="safeImageUrl(state.event.imageUrl)" class="booking-poster" :src="state.event.imageUrl" :alt="`${t('Affiche', 'Poster')}: ${state.event.title}`" />
        <p class="dialog-intro">
          {{ formatDate(state.event.date) }} · {{ state.event.venue }}<br />
          {{ state.event.address || t("Lieu du concert", "Concert venue") }}
          <template v-if="googleMapsDirections(state.event)"> · <a class="map-link" :href="googleMapsDirections(state.event)" target="_blank" rel="noopener noreferrer">{{ t("Ouvrir l’itinéraire Google Maps", "Open Google Maps directions") }} ↗</a></template><br />
          {{ site.paymentsEnabled
            ? t("Le paiement se fait par demande Mobile Money sur le numéro indiqué.", "A Mobile Money payment request will be sent to the number you provide.")
            : t("Les réservations payantes sont temporairement indisponibles. Les billets gratuits restent réservables.", "Paid bookings are temporarily unavailable. Free tickets can still be booked.") }}
        </p>
        <form class="form-grid" @submit.prevent="submit">
          <label>{{ t("Catégorie de billet", "Ticket category") }}
            <select v-model="form.categoryId" required>
              <option v-for="category in categories" :key="category.id" :value="category.id" :disabled="isUnavailable(category)">{{ categoryLabel(category) }}</option>
            </select>
          </label>
          <label>{{ t("Nom complet", "Full name") }}<input v-model="form.name" autocomplete="name" maxlength="100" required /></label>
          <label>{{ t("Adresse e-mail", "Email address") }}<input v-model="form.email" type="email" autocomplete="email" maxlength="254" required /></label>
          <Transition name="slide-fade">
            <label v-if="needsPhone">{{ t("Numéro Mobile Money RDC", "DRC Mobile Money number") }}<input v-model="form.phoneNumber" type="tel" autocomplete="tel" placeholder="+243…" required />
              <span class="operator-row">
                <span v-for="operator in ['Airtel Money', 'Orange Money', 'M-Pesa']" :key="operator" class="operator-chip" :class="{ 'is-active': phoneOperator?.name === operator }">{{ operator }}</span>
              </span>
              <span v-if="phoneOperator?.key === 'unknown' && site.paymentProvider === 'pawapay'" class="field-help operator-warning">{{ t("Numéro non reconnu : utilisez un numéro Airtel, Orange ou Vodacom.", "Number not recognised: use an Airtel, Orange or Vodacom number.") }}</span>
              <span v-if="site.paymentSandbox" class="field-help operator-warning">{{ t("Mode test pawaPay : aucun argent réel n’est débité.", "pawaPay test mode: no real money is charged.") }}</span>
            </label>
          </Transition>
          <label>{{ t("Nombre de billets", "Number of tickets") }}
            <select v-model.number="form.quantity">
              <option v-for="n in 8" :key="n" :value="n" :disabled="n > maxQuantity">{{ n }} {{ n === 1 ? t("billet", "ticket") : t("billets", "tickets") }}</option>
            </select>
          </label>
          <p class="form-error" role="alert">{{ error }}</p>
          <button class="button button-gold" type="submit" :disabled="submitting">{{ t("Obtenir mes billets", "Get my tickets") }} <span>→</span></button>
        </form>
      </div>

      <div v-else-if="state.view === 'pending'" key="pending">
        <div class="section-label"><span>{{ t("Paiement Mobile Money", "Mobile Money payment") }}</span></div>
        <div class="pending-phone" aria-hidden="true"><span>📱</span><i></i><i></i><i></i></div>
        <h2>{{ state.reviewing ? t("Vérification en cours", "Verification in progress") : t("Confirmez la demande sur votre téléphone", "Confirm the request on your phone") }}</h2>
        <p class="dialog-intro"><template v-if="state.amount !== ''">{{ t("Montant", "Amount") }} : {{ state.amount }} {{ state.currency }}. </template>{{ t("Vérifiez la demande de paiement envoyée à votre numéro Mobile Money et saisissez votre code PIN sur votre téléphone uniquement.", "Approve the payment prompt sent to your Mobile Money number. Enter your PIN on your phone only.") }}</p>
        <div class="demo-banner" role="status" aria-live="polite">{{ state.statusMessage || (state.reviewing
          ? t("Le paiement est toujours en attente. L’équipe doit vérifier la transaction ; vos places restent retenues.", "Payment is still pending. The team must review the transaction; your seats remain held.")
          : t("En attente de confirmation du prestataire. Ne fermez pas cette fenêtre ; vos billets seront affichés dès confirmation.", "Waiting for provider confirmation. Keep this window open; your tickets will appear once confirmed.")) }}</div>
        <p class="field-help">{{ t("Référence de réservation", "Reservation reference") }} : {{ state.reservationId }} · <a :href="whatsappUrl" target="_blank" rel="noopener noreferrer">{{ t("Besoin d’aide ?", "Need help?") }}</a></p>
      </div>

      <div v-else-if="state.view === 'confirmation'" key="confirmation">
        <div class="confetti" aria-hidden="true"><i v-for="n in 14" :key="n" :style="{ '--n': n }"></i></div>
        <div class="section-label"><span>{{ t("À très bientôt !", "See you soon!") }}</span></div>
        <h2>{{ t("Vos billets sont prêts.", "Your tickets are ready.") }}</h2>
        <p class="dialog-intro">{{ t("Enregistrez ou imprimez cette page et présentez un QR code par personne à l’entrée.", "Save or print this page and present one QR code per person at the entrance.") }}</p>
        <div class="demo-banner">{{ state.paid ? t("Paiement confirmé.", "Payment confirmed.") : t("Aucun paiement n’a été prélevé.", "No payment has been charged.") }}
          {{ state.emailSent
            ? t("La confirmation a été envoyée par e-mail ; un rappel partira environ six heures avant le concert.", "A confirmation email has been sent; a reminder will be sent about six hours before the concert.")
            : t("La confirmation n’a pas pu être envoyée par e-mail. Conservez vos billets affichés ici.", "The confirmation email could not be sent. Please keep the tickets displayed here.") }}</div>
        <div class="ticket-results">
          <article v-for="(ticket, index) in state.tickets" :key="ticket.code" class="ticket-result" :style="{ '--ticket-color': ticket.color, '--i': index }">
            <img v-if="safeImageUrl(ticket.imageUrl)" class="ticket-poster" :src="ticket.imageUrl" :alt="`${t('Affiche', 'Poster')} : ${ticket.eventTitle}`" />
            <div>
              <span class="ticket-category">{{ ticket.categoryName }}</span>
              <h3>{{ ticket.eventTitle }}</h3>
              <p>{{ formatDate(ticket.eventDate) }} · {{ ticket.eventVenue }}</p>
              <p>{{ ticket.eventAddress }}</p>
              <p v-if="googleMapsDirections(ticket)"><a class="map-link" :href="googleMapsDirections(ticket)" target="_blank" rel="noopener noreferrer">{{ t("Itinéraire Google Maps", "Google Maps directions") }} ↗</a></p>
              <p>{{ priceLabel(ticket.price) }}</p>
              <p class="ticket-code">{{ ticket.code }}</p>
            </div>
            <img class="ticket-qr" :src="ticket.qrData" :alt="`${t('QR code unique du billet', 'Unique QR code for ticket')} ${ticket.code}`" />
          </article>
        </div>
        <button class="button button-gold" type="button" @click="print">{{ t("Imprimer les billets", "Print tickets") }} <span>↗</span></button>
      </div>

      <div v-else-if="state.view === 'outcome'" key="outcome">
        <div class="section-label"><span>{{ t("État du paiement", "Payment status") }}</span></div>
        <h2>{{ state.outcome?.status === "paid_needs_review" ? t("Vérification nécessaire", "Review required") : t("Paiement non confirmé", "Payment not confirmed") }}</h2>
        <p class="dialog-intro">{{ state.outcome?.failureReason || t("Le paiement n’a pas été confirmé.", "The payment was not confirmed.") }}</p>
        <p><a class="button button-gold" :href="whatsappUrl" target="_blank" rel="noopener noreferrer">{{ t("Contacter le chœur", "Contact the choir") }} →</a></p>
      </div>
    </Transition>
  </dialog>
</template>
