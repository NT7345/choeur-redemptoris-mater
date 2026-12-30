<script setup>
import { computed, ref } from "vue";
import { useRoute } from "vue-router";
import { t } from "../composables/i18n.js";
import { pinnedEvent, now, ticketSalesState } from "../composables/content.js";
import { formatDate, formatTime, countdownParts } from "../composables/format.js";

// Bannière de l'événement épinglé, en haut de toutes les pages publiques.
const route = useRoute();
const dismissed = ref(sessionStorage.getItem("choir-pinned-dismissed") || "");

const event = pinnedEvent;
const eventPath = computed(() => (event.value ? `/evenements/${encodeURIComponent(event.value.id)}` : "/"));
const visible = computed(() => event.value &&
  dismissed.value !== event.value.id &&
  route.name !== "admin" &&
  route.path !== eventPath.value);
const salesOpen = computed(() => event.value && ticketSalesState(event.value.date, now.value) === "open");
const countdown = computed(() => {
  if (!event.value) return "";
  const p = countdownParts(event.value.date, now.value);
  if (p.days + p.hours + p.minutes + p.seconds === 0) return t("C’est maintenant !", "It's happening now!");
  return p.days > 0
    ? t(`J-${p.days}`, `${p.days} day${p.days > 1 ? "s" : ""} to go`)
    : t(`Dans ${p.hours} h ${String(p.minutes).padStart(2, "0")}`, `In ${p.hours} h ${String(p.minutes).padStart(2, "0")}`);
});

function dismiss() {
  dismissed.value = event.value.id;
  sessionStorage.setItem("choir-pinned-dismissed", event.value.id);
}
</script>

<template>
  <Transition name="banner">
    <aside v-if="visible" class="pinned-banner" :aria-label="t('Événement à la une', 'Featured event')">
      <div class="pinned-inner">
        <span class="pinned-badge"><i aria-hidden="true">♪</i>{{ t("À ne pas manquer", "Don't miss it") }}</span>
        <RouterLink class="pinned-text" :to="eventPath">
          <strong>{{ event.title }}</strong>
          <span>{{ formatDate(event.date) }} · {{ formatTime(event.date) }} · {{ event.venue }}</span>
        </RouterLink>
        <span class="pinned-countdown" aria-live="off">{{ countdown }}</span>
        <div class="pinned-actions">
          <RouterLink class="pinned-link" :to="eventPath">{{ t("Voir l’événement", "View event") }}</RouterLink>
          <RouterLink v-if="salesOpen" class="pinned-buy" :to="{ path: eventPath, hash: '#billets' }">🎟 {{ t("Acheter mon billet", "Buy my ticket") }}</RouterLink>
        </div>
        <button class="pinned-close" type="button" :aria-label="t('Masquer cette annonce', 'Hide this announcement')" @click="dismiss">×</button>
      </div>
    </aside>
  </Transition>
</template>
