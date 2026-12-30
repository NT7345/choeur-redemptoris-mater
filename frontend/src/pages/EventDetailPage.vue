<script setup>
import { computed, ref, watch, nextTick, onMounted, onBeforeUnmount } from "vue";
import { useRoute } from "vue-router";
import { t } from "../composables/i18n.js";
import { site, contentLoaded, now, eventStatus, ticketSalesState } from "../composables/content.js";
import { formatDate, formatTime, googleMapsDirections, priceLabel, currencyRateLabel, safeImageUrl, safeUrl, safeAudioUrl } from "../composables/format.js";
import { openBooking } from "../composables/booking.js";
import { showToast } from "../composables/toast.js";
import EventStatus from "../components/EventStatus.vue";

const route = useRoute();
const event = computed(() => site.events.find(item => item.id === route.params.id));
const status = computed(() => (event.value ? eventStatus(event.value.date, now.value) : "upcoming"));
const salesOpen = computed(() => event.value && status.value !== "past" && ticketSalesState(event.value.date, now.value) === "open");
const mapLink = computed(() => googleMapsDirections(event.value));
const cheapest = computed(() => {
  const prices = (event.value?.categories || []).map(category => Number(category.price));
  return prices.length ? Math.min(...prices) : null;
});
const player = ref(null);
const audioStatus = ref("");
const ticketsSection = ref(null);
const quickActions = ref(null);
const visibleTargets = ref(new Set());
const ticketsInView = computed(() => visibleTargets.value.size > 0);
const highlight = ref(false);
let observer;

watch(() => event.value?.audioUrl, async audioUrl => {
  if (!safeAudioUrl(audioUrl)) return;
  audioStatus.value = t("La lecture automatique peut être bloquée par votre navigateur.", "Autoplay may be blocked by your browser.");
  await nextTick();
  player.value?.play()
    .then(() => { audioStatus.value = t("La musique accompagne votre visite.", "Enjoy the music as you explore."); })
    .catch(() => { audioStatus.value = t("Appuyez sur lecture pour écouter la musique de l’événement.", "Press play to hear the event soundtrack."); });
}, { immediate: true });

function goToTickets() {
  const element = ticketsSection.value;
  if (!element) return;
  const top = element.getBoundingClientRect().top + window.scrollY - 90;
  window.scrollTo({ top, behavior: "smooth" });
  highlight.value = false;
  requestAnimationFrame(() => { highlight.value = true; });
  setTimeout(() => { highlight.value = false; }, 2200);
}

// Arrivée par la bannière ou le lien /concert/billets : on descend à la billetterie.
watch([() => route.hash, event], async ([hash, current]) => {
  if (hash !== "#billets" || !current) return;
  await nextTick();
  setTimeout(goToTickets, 350);
}, { immediate: true });

// Le bouton flottant se cache quand la billetterie ou le bouton du haut sont visibles.
watch([ticketsSection, quickActions], elements => {
  observer?.disconnect();
  visibleTargets.value = new Set();
  if (!("IntersectionObserver" in window)) return;
  observer = new IntersectionObserver(entries => {
    const next = new Set(visibleTargets.value);
    entries.forEach(entry => (entry.isIntersecting ? next.add(entry.target) : next.delete(entry.target)));
    visibleTargets.value = next;
  }, { threshold: 0.15 });
  elements.filter(Boolean).forEach(element => observer.observe(element));
});
onBeforeUnmount(() => observer?.disconnect());

const shareUrl = computed(() => `${location.origin}/evenements/${encodeURIComponent(route.params.id)}`);
const whatsappShare = computed(() => event.value
  ? `https://wa.me/?text=${encodeURIComponent(`${event.value.title} · ${formatDate(event.value.date)} — ${t("Réservez vos billets", "Book your tickets")} : ${shareUrl.value}`)}`
  : "");

async function copyLink() {
  try {
    await navigator.clipboard.writeText(shareUrl.value);
    showToast(t("Lien copié : partagez-le avec vos proches !", "Link copied: share it with your friends!"));
  } catch {
    showToast(shareUrl.value);
  }
}

onMounted(() => { if (!route.hash) window.scrollTo({ top: 0 }); });
</script>

<template>
  <div class="page">
    <section class="section event-detail-page">
      <RouterLink class="underlined-link event-back" to="/evenements">{{ t("← Tous les événements", "← All events") }}</RouterLink>
      <div v-if="event" class="event-detail-grid">
        <div class="event-detail-poster" v-reveal="'left'">
          <img v-if="safeImageUrl(event.imageUrl)" :src="event.imageUrl" :alt="`${t('Affiche', 'Poster')}: ${event.title}`" />
        </div>
        <div class="event-detail-copy" v-reveal="'right'">
          <div class="section-label"><span>{{ event.isPinned ? t("📌 À la une", "📌 Featured") : t("Événement du chœur", "Choir event") }}</span></div>
          <h1>{{ event.title }}</h1>
          <p class="detail-date">{{ formatDate(event.date) }} · {{ formatTime(event.date) }}</p>
          <div class="detail-countdown"><EventStatus :date="event.date" :variant="status === 'upcoming' ? 'tiles' : 'inline'" /></div>
          <div v-if="salesOpen" ref="quickActions" class="detail-quick-actions">
            <button class="button button-gold button-shine" type="button" @click="goToTickets">🎟 {{ t("Acheter mon billet", "Buy my ticket") }} <span>↓</span></button>
            <span v-if="cheapest !== null" class="detail-from">{{ t("à partir de", "from") }} <strong>{{ priceLabel(cheapest) }}</strong></span>
          </div>
          <p class="detail-description">{{ event.description }}</p>
          <div class="detail-venue">
            <strong>{{ event.venue }}</strong><span>{{ event.address }}</span>
            <a v-if="mapLink" class="map-link" :href="mapLink" target="_blank" rel="noopener noreferrer">📍 {{ t("Itinéraire Google Maps", "Google Maps directions") }} ↗</a>
          </div>
          <div v-if="safeAudioUrl(event.audioUrl)" class="event-audio">
            <span><i class="audio-bars" aria-hidden="true"><b></b><b></b><b></b></i>{{ t("Ambiance musicale", "Event soundtrack") }}</span>
            <audio ref="player" :src="event.audioUrl" autoplay controls preload="auto"></audio>
            <p aria-live="polite">{{ audioStatus }}</p>
          </div>
          <div class="share-row">
            <span>{{ t("Partager ce concert", "Share this concert") }}</span>
            <a class="share-button" :href="whatsappShare" target="_blank" rel="noopener noreferrer">WhatsApp ↗</a>
            <button class="share-button" type="button" @click="copyLink">{{ t("Copier le lien", "Copy link") }}</button>
          </div>
          <div>
            <template v-if="status === 'past'">
              <a v-if="safeUrl(event.galleryUrl)" class="button button-gold" :href="event.galleryUrl" target="_blank" rel="noopener noreferrer">{{ t("Voir les souvenirs", "View memories") }} ↗</a>
              <RouterLink v-else class="button button-gold" to="/souvenirs">{{ t("Voir les souvenirs", "View memories") }} →</RouterLink>
            </template>
            <p v-else-if="!salesOpen" class="event-meta">{{ t("La billetterie est fermée depuis deux heures après le début de l’activité.", "Ticket sales closed two hours after the event began.") }}</p>
          </div>
        </div>
      </div>

      <section v-if="event && salesOpen" id="billets" ref="ticketsSection" class="ticket-office" :class="{ 'is-highlighted': highlight }" :aria-label="t('Billetterie', 'Ticket office')">
        <div class="ticket-office-heading">
          <div>
            <div class="section-label"><span>🎟</span> <span>{{ t("Billetterie", "Ticket office") }}</span></div>
            <h2>{{ t("Choisissez", "Choose") }} <em>{{ t("votre billet.", "your ticket.") }}</em></h2>
          </div>
          <p class="currency-note">{{ currencyRateLabel() }} · {{ t("taux indicatif", "indicative rate") }}</p>
        </div>
        <div class="detail-categories" v-reveal:stagger>
          <article v-for="category in event.categories || []" :key="category.id" class="detail-category ticket-stub" :class="{ 'sold-out': (category.remaining ?? category.capacity) === 0 }" :style="{ '--ticket-color': category.color }">
            <span class="detail-category-name">{{ category.name }}</span>
            <strong>{{ priceLabel(category.price) }}</strong>
            <small>{{ (category.remaining ?? category.capacity) === 0 ? t("Complet", "Sold out") : `${category.remaining ?? category.capacity} ${t("place(s) restante(s)", "seat(s) remaining")}` }}</small>
          </article>
        </div>
        <div class="ticket-office-footer">
          <button class="button button-gold button-shine" type="button" @click="openBooking(event.id)">{{ t("Réserver mes billets", "Book tickets") }} <span>→</span></button>
          <p class="field-help">{{ t("Jusqu’à 8 billets par réservation. Un QR code nominatif par personne, à présenter à l’entrée.", "Up to 8 tickets per booking. One personal QR code per person, to show at the entrance.") }}</p>
        </div>
      </section>

      <p v-if="!event && contentLoaded" class="empty-state">{{ t("Cet événement est introuvable.", "This event could not be found.") }}</p>
      <p v-else-if="!event" class="empty-state shimmer">{{ t("Chargement de l’événement…", "Loading event…") }}</p>
    </section>

    <Transition name="float-cta">
      <button v-if="event && salesOpen && !ticketsInView" class="floating-ticket-cta" type="button" @click="goToTickets">🎟 {{ t("Acheter mon billet", "Buy my ticket") }}</button>
    </Transition>
  </div>
</template>
