<script setup>
import { computed } from "vue";
import { t, dateLocale } from "../composables/i18n.js";
import { now, eventStatus } from "../composables/content.js";
import { formatDate, formatTime, googleMapsDirections, safeImageUrl, safeUrl } from "../composables/format.js";
import EventStatus from "./EventStatus.vue";

const props = defineProps({ event: { type: Object, required: true } });

const status = computed(() => eventStatus(props.event.date, now.value));
const date = computed(() => new Date(props.event.date));
const month = computed(() => new Intl.DateTimeFormat(dateLocale(), { month: "short" }).format(date.value).replace(".", ""));
const day = computed(() => new Intl.DateTimeFormat("fr-BE", { day: "2-digit" }).format(date.value));
const mapLink = computed(() => googleMapsDirections(props.event));
</script>

<template>
  <article class="event-card" :class="{ 'past-event': status === 'past' }">
    <div class="event-date"><span class="month">{{ month }}</span><span class="day">{{ day }}</span></div>
    <img v-if="safeImageUrl(event.imageUrl)" class="event-poster" :src="event.imageUrl" :alt="`${t('Affiche', 'Poster')}: ${event.title}`" loading="lazy" />
    <div class="event-info">
      <h3>{{ event.title }}</h3>
      <div class="event-meta">
        {{ formatDate(event.date) }} · {{ formatTime(event.date) }}<br />{{ event.venue }}
        <template v-if="mapLink"><br /><a class="map-link" :href="mapLink" target="_blank" rel="noopener noreferrer">📍 {{ event.address || t("Lieu du concert", "Concert venue") }} · {{ t("Itinéraire Google Maps", "Google Maps directions") }} ↗</a></template>
      </div>
    </div>
    <div class="event-description">{{ event.description }}<EventStatus :date="event.date" /></div>
    <div class="event-buy">
      <template v-if="status === 'past'">
        <a v-if="safeUrl(event.galleryUrl)" class="button" :href="event.galleryUrl" target="_blank" rel="noopener noreferrer">{{ t("Voir les souvenirs", "View memories") }} ↗</a>
        <RouterLink v-else class="button" to="/souvenirs">{{ t("Voir les souvenirs", "View memories") }} →</RouterLink>
      </template>
      <RouterLink v-else class="button event-more" :to="`/evenements/${encodeURIComponent(event.id)}`">{{ t("Voir plus", "View details") }} <span aria-hidden="true">→</span></RouterLink>
    </div>
  </article>
</template>
