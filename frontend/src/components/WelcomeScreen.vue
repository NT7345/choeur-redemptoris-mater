<script setup>
import { onMounted, onBeforeUnmount, ref, nextTick } from "vue";
import { t } from "../composables/i18n.js";
import { prefersReducedMotion } from "../composables/motion.js";

const emit = defineEmits(["active"]);
const visible = ref(false);
const skipButton = ref(null);
const title = "Redemptoris Mater";
let timer;

onMounted(async () => {
  if (sessionStorage.getItem("choir-welcome-seen") === "true" || prefersReducedMotion()) return;
  sessionStorage.setItem("choir-welcome-seen", "true");
  visible.value = true;
  document.body.classList.add("welcome-active");
  emit("active", true);
  await nextTick();
  skipButton.value?.focus();
  timer = setTimeout(dismiss, 2900);
});

function dismiss() {
  if (!visible.value) return;
  clearTimeout(timer);
  visible.value = false;
  document.body.classList.remove("welcome-active");
  emit("active", false);
  document.querySelector(".site-header .brand")?.focus();
}

onBeforeUnmount(() => clearTimeout(timer));
</script>

<template>
  <Transition name="welcome">
    <div v-if="visible" class="welcome-screen" role="dialog" aria-modal="true" :aria-label="t('Bienvenue', 'Welcome')">
      <div class="welcome-orbit welcome-orbit-one" aria-hidden="true"></div>
      <div class="welcome-orbit welcome-orbit-two" aria-hidden="true"></div>
      <div class="welcome-staff" aria-hidden="true">
        <span v-for="line in 5" :key="line" :style="{ '--line': line }"></span>
      </div>
      <span v-for="n in 7" :key="n" class="welcome-float-note" :style="{ '--n': n }" aria-hidden="true">{{ n % 2 ? "♪" : "♫" }}</span>
      <div class="welcome-content">
        <div class="welcome-mark" aria-hidden="true"><span>RM</span><i>♪</i></div>
        <span class="welcome-kicker">{{ t("Chœur des petits chanteurs", "Children's Choir") }}</span>
        <h1 class="welcome-title" :aria-label="title">
          <span v-for="(letter, index) in title" :key="index" class="welcome-letter" :style="{ '--i': index }" aria-hidden="true">{{ letter === " " ? " " : letter }}</span>
        </h1>
        <p>{{ t("La musique nous unit.", "Music brings us together.") }}</p>
        <span class="welcome-flourish" aria-hidden="true"></span>
        <button ref="skipButton" class="welcome-skip" type="button" @click="dismiss">
          {{ t("Entrer sur le site", "Enter the website") }} <span aria-hidden="true">→</span>
        </button>
      </div>
    </div>
  </Transition>
</template>
