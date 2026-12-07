<script setup>
import { onMounted, onBeforeUnmount, ref } from "vue";
import { prefersReducedMotion } from "../composables/motion.js";

// Nombre qui « compte » jusqu'à sa valeur quand il apparaît à l'écran.
const props = defineProps({
  value: { type: Number, required: true },
  duration: { type: Number, default: 1600 },
  from: { type: Number, default: 0 }
});

const display = ref(props.from);
const root = ref(null);
let observer;
let frame;

function run() {
  const start = performance.now();
  const tick = timestamp => {
    const progress = Math.min(1, (timestamp - start) / props.duration);
    const eased = 1 - Math.pow(1 - progress, 3);
    display.value = Math.round(props.from + (props.value - props.from) * eased);
    if (progress < 1) frame = requestAnimationFrame(tick);
  };
  frame = requestAnimationFrame(tick);
}

onMounted(() => {
  if (prefersReducedMotion() || !("IntersectionObserver" in window)) {
    display.value = props.value;
    return;
  }
  observer = new IntersectionObserver(entries => {
    if (entries.some(entry => entry.isIntersecting)) {
      observer.disconnect();
      run();
    }
  }, { threshold: 0.4 });
  observer.observe(root.value);
});

onBeforeUnmount(() => {
  observer?.disconnect();
  cancelAnimationFrame(frame);
});
</script>

<template>
  <span ref="root">{{ display }}</span>
</template>
