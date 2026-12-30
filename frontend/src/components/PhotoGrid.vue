<script setup>
import { ref, computed } from "vue";
import { t } from "../composables/i18n.js";

// Grille de photos avec agrandissement au clic (visionneuse).
const props = defineProps({
  photos: { type: Array, default: () => [] },
  limit: { type: Number, default: 0 },
  gridClass: { type: String, default: "" }
});

const vFocus = { mounted: el => el.focus() };
const shown = computed(() => (props.limit ? props.photos.slice(0, props.limit) : props.photos));
const viewerIndex = ref(-1);

function open(index) { viewerIndex.value = index; }
function close() { viewerIndex.value = -1; }
function step(delta) {
  const count = shown.value.length;
  viewerIndex.value = (viewerIndex.value + delta + count) % count;
}
function onKey(event) {
  if (event.key === "Escape") close();
  if (event.key === "ArrowRight") step(1);
  if (event.key === "ArrowLeft") step(-1);
}
</script>

<template>
  <div class="choir-photo-grid" :class="gridClass" v-reveal:stagger>
    <p v-if="!shown.length" class="choir-photo-empty">
      <span class="empty-notes" aria-hidden="true">♪ ♫ ♪</span>
      {{ t("Les photos du chœur seront bientôt ajoutées.", "Choir photos will be added soon.") }}
    </p>
    <figure v-for="(photo, index) in shown" :key="photo.id || photo.imageUrl" class="choir-photo-card">
      <button type="button" class="photo-open" :aria-label="`${t('Agrandir la photo', 'Enlarge photo')} ${index + 1}`" @click="open(index)">
        <img :src="photo.imageUrl" :alt="`${t('Photo du chœur', 'Choir photo')} ${index + 1}`" :loading="index > 2 ? 'lazy' : 'eager'" />
      </button>
      <figcaption>{{ t("Chœur Redemptoris Mater", "Redemptoris Mater Choir") }}</figcaption>
    </figure>
  </div>
  <Teleport to="body">
    <Transition name="lightbox">
      <div v-if="viewerIndex >= 0" class="lightbox" role="dialog" aria-modal="true" :aria-label="t('Visionneuse de photos', 'Photo viewer')" tabindex="-1" @keydown="onKey" @click.self="close" v-focus>
        <button class="lightbox-close" type="button" :aria-label="t('Fermer', 'Close')" @click="close">×</button>
        <button v-if="shown.length > 1" class="lightbox-nav prev" type="button" :aria-label="t('Photo précédente', 'Previous photo')" @click="step(-1)">‹</button>
        <Transition name="lightbox-image" mode="out-in">
          <img :key="viewerIndex" :src="shown[viewerIndex].imageUrl" :alt="`${t('Photo du chœur', 'Choir photo')} ${viewerIndex + 1}`" />
        </Transition>
        <button v-if="shown.length > 1" class="lightbox-nav next" type="button" :aria-label="t('Photo suivante', 'Next photo')" @click="step(1)">›</button>
        <span class="lightbox-count">{{ viewerIndex + 1 }} / {{ shown.length }}</span>
      </div>
    </Transition>
  </Teleport>
</template>
