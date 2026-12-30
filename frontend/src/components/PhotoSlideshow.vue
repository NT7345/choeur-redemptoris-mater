<script setup>
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { t } from "../composables/i18n.js";
import { prefersReducedMotion } from "../composables/motion.js";

const props = defineProps({
  photos: { type: Array, required: true },
  caption: { type: String, default: "" }
});

const currentIndex = ref(0);
const userOptIn = ref(false);
const paused = ref(prefersReducedMotion());
const currentPhoto = computed(() => props.photos[currentIndex.value]);
let timer;

function show(index) {
  currentIndex.value = (index + props.photos.length) % props.photos.length;
}

function step(offset) {
  show(currentIndex.value + offset);
}

function togglePlayback() {
  paused.value = !paused.value;
  userOptIn.value = !paused.value;
}

function syncTimer() {
  clearInterval(timer);
  if (props.photos.length < 2 || paused.value ||
      (prefersReducedMotion() && !userOptIn.value))
    return;
  timer = setInterval(() => step(1), 5500);
}

watch([currentIndex, paused], syncTimer);
onMounted(syncTimer);
onUnmounted(() => clearInterval(timer));
</script>

<template>
  <div class="news-photo-slideshow" role="region" aria-roledescription="diaporama" :aria-label="caption">
    <div class="news-photo-stage">
      <img v-if="currentPhoto" class="news-photo-slide-image" :src="currentPhoto.imageUrl" :alt="`${caption} · ${currentIndex + 1}`" />
      <button
        v-if="photos.length > 1"
        class="news-photo-tap-zone previous"
        type="button"
        :aria-label="t('Photo précédente', 'Previous photo')"
        @click="step(-1)"
      ></button>
      <button
        v-if="photos.length > 1"
        class="news-photo-tap-zone next"
        type="button"
        :aria-label="t('Photo suivante', 'Next photo')"
        @click="step(1)"
      ></button>
      <div class="news-photo-controls">
        <p class="news-photo-caption">{{ caption }}</p>
        <div v-if="photos.length > 1" class="news-photo-dots" role="group" :aria-label="t('Choisir une photo', 'Choose a photo')">
          <button
            v-for="(_, index) in photos"
            :key="`${index}-${photos[index].imageUrl}`"
            class="news-photo-dot"
            :class="{ active: index === currentIndex }"
            type="button"
            :aria-label="t(`Afficher la photo ${index + 1}`, `Show photo ${index + 1}`)"
            :aria-pressed="index === currentIndex"
            @click="show(index)"
          ></button>
        </div>
        <button
          v-if="photos.length > 1"
          class="news-photo-toggle"
          type="button"
          :aria-label="paused ? t('Lancer le diaporama', 'Play slideshow') : t('Mettre en pause le diaporama', 'Pause slideshow')"
          @click="togglePlayback"
        >
          <span aria-hidden="true">{{ paused ? "▶" : "Ⅱ" }}</span>
        </button>
      </div>
    </div>
  </div>
</template>
