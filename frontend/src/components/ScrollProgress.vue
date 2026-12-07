<script setup>
import { onMounted, onBeforeUnmount, ref } from "vue";

// Fine barre dorée en haut de l'écran qui suit la lecture de la page.
const progress = ref(0);
let frame;

function update() {
  cancelAnimationFrame(frame);
  frame = requestAnimationFrame(() => {
    const max = document.documentElement.scrollHeight - window.innerHeight;
    progress.value = max > 0 ? Math.min(1, window.scrollY / max) : 0;
  });
}

onMounted(() => {
  update();
  window.addEventListener("scroll", update, { passive: true });
  window.addEventListener("resize", update);
});
onBeforeUnmount(() => {
  window.removeEventListener("scroll", update);
  window.removeEventListener("resize", update);
});
</script>

<template>
  <div class="scroll-progress" aria-hidden="true" :style="{ transform: `scaleX(${progress})` }"></div>
</template>
