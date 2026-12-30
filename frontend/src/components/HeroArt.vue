<script setup>
import { computed, onMounted, onBeforeUnmount, ref } from "vue";
import { t } from "../composables/i18n.js";
import { site } from "../composables/content.js";
import { prefersReducedMotion } from "../composables/motion.js";

// Illustration de l'accueil. Quand des photos du chœur existent, elles défilent
// en fondu dans l'arche ; sinon, l'illustration animée est affichée.
const photos = computed(() => (site.choirPhotos || []).slice(0, 6));
const current = ref(0);
const root = ref(null);
let timer;

function onPointerMove(event) {
  if (prefersReducedMotion() || !root.value) return;
  const rect = root.value.getBoundingClientRect();
  const x = (event.clientX - rect.left) / rect.width - 0.5;
  const y = (event.clientY - rect.top) / rect.height - 0.5;
  root.value.style.setProperty("--px", x.toFixed(3));
  root.value.style.setProperty("--py", y.toFixed(3));
}

onMounted(() => {
  timer = setInterval(() => {
    if (photos.value.length > 1) current.value = (current.value + 1) % photos.value.length;
  }, 5000);
});
onBeforeUnmount(() => clearInterval(timer));
</script>

<template>
  <div ref="root" class="hero-art" :class="{ 'has-photos': photos.length }" :aria-label="t('Illustration de notes de musique', 'Illustration of musical notes')" @pointermove="onPointerMove">
    <div v-if="photos.length" class="hero-photos">
      <img v-for="(photo, index) in photos" :key="photo.id || photo.imageUrl" :class="{ active: index === current }" :src="photo.imageUrl" :alt="index === current ? t('Le chœur en images', 'The choir in pictures') : ''" />
    </div>
    <template v-else>
      <div class="art-sun"></div>
      <div class="art-ring art-ring-one"></div>
      <div class="art-ring art-ring-two"></div>
      <span class="art-note art-note-one">♪</span>
      <span class="art-note art-note-two">♫</span>
      <span class="art-star">✳</span>
      <div class="art-equalizer" aria-hidden="true"><i v-for="bar in 9" :key="bar" :style="{ '--bar': bar }"></i></div>
    </template>
    <div class="art-caption"><span>{{ t("Qui bene cantat", "Whoever sings well") }}</span><strong>{{ t("Bis orat", "prays twice") }}</strong></div>
    <span class="art-bottom-label">Redemptoris mater · CHŒUR</span>
  </div>
</template>
