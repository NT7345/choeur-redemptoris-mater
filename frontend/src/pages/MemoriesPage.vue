<script setup>
import { computed } from "vue";
import { t } from "../composables/i18n.js";
import { site, now, eventStatus } from "../composables/content.js";
import { formatDate, safeUrl, safeImageUrl } from "../composables/format.js";

const galleries = computed(() => site.events
  .filter(event => event.galleryUrl && safeUrl(event.galleryUrl) && eventStatus(event.date, now.value) === "past")
  .sort((a, b) => new Date(b.date) - new Date(a.date)));
</script>

<template>
  <div class="page">
    <section class="section gallery-section">
      <div class="section-label" v-reveal><span>04</span> <span>{{ t("Après le dernier accord", "After the final note") }}</span></div>
      <div class="gallery-content">
        <div v-reveal="'left'">
          <h2>{{ t("Les beaux moments", "Beautiful moments") }}<br />{{ t("se", "are meant to be") }} <em>{{ t("partagent.", "shared.") }}</em></h2>
          <p>{{ t("Nos concerts sont aussi de précieux souvenirs. Retrouvez les albums photo partagés après chaque événement, et revivez l’émotion des voix qui s’élèvent ensemble.", "Our concerts create precious memories. Browse the photo albums shared after each event and relive the emotion of voices rising together.") }}</p>
        </div>
        <div class="gallery-list" v-reveal:stagger>
          <p v-if="!galleries.length" class="gallery-empty">{{ t("Les souvenirs s’afficheront ici dès qu’ils seront disponibles.", "Memories will appear here as they become available.") }}</p>
          <a v-for="event in galleries" :key="event.id" class="gallery-item" :href="event.galleryUrl" target="_blank" rel="noopener noreferrer">
            <img v-if="safeImageUrl(event.imageUrl)" class="gallery-thumb" :src="event.imageUrl" alt="" loading="lazy" />
            <span class="gallery-title">{{ event.title }}<small>{{ formatDate(event.date) }}</small></span>
            <span aria-hidden="true">↗</span>
          </a>
        </div>
      </div>
    </section>
  </div>
</template>
