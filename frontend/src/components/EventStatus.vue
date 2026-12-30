<script setup>
import { computed } from "vue";
import { t } from "../composables/i18n.js";
import { now, eventStatus } from "../composables/content.js";
import { countdownParts } from "../composables/format.js";

// Compte à rebours d'un concert. variant="tiles" affiche de grandes cases animées.
const props = defineProps({
  date: { type: String, required: true },
  variant: { type: String, default: "inline" }
});

const status = computed(() => eventStatus(props.date, now.value));
const parts = computed(() => countdownParts(props.date, now.value));
const pad = value => String(value).padStart(2, "0");

const tiles = computed(() => [
  { key: "days", value: String(parts.value.days), label: t("jours", "days") },
  { key: "hours", value: pad(parts.value.hours), label: t("heures", "hours") },
  { key: "minutes", value: pad(parts.value.minutes), label: t("minutes", "minutes") },
  { key: "seconds", value: pad(parts.value.seconds), label: t("secondes", "seconds") }
]);

const inlineText = computed(() => {
  if (status.value === "in-progress") return t("En cours…", "In progress…");
  if (status.value === "past") return t("Événement déjà passé", "Event has ended");
  const p = parts.value;
  return t(
    `Dans ${p.days} j · ${pad(p.hours)} h · ${pad(p.minutes)} min · ${pad(p.seconds)} s`,
    `In ${p.days} d · ${pad(p.hours)} h · ${pad(p.minutes)} min · ${pad(p.seconds)} sec`
  );
});
</script>

<template>
  <div v-if="variant === 'tiles' && status === 'upcoming'" class="countdown-tiles" role="timer" :aria-label="inlineText">
    <div v-for="tile in tiles" :key="tile.key" class="countdown-tile" aria-hidden="true">
      <Transition name="tick">
        <strong :key="tile.value">{{ tile.value }}</strong>
      </Transition>
      <span>{{ tile.label }}</span>
    </div>
  </div>
  <span v-else class="event-status" :class="{ 'is-in-progress': status === 'in-progress', 'is-past': status === 'past', 'is-live': status === 'in-progress' }">
    <i v-if="status === 'in-progress'" class="live-dot" aria-hidden="true"></i>{{ inlineText }}
  </span>
</template>
