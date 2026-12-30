<script setup>
import { computed, onMounted, onBeforeUnmount, ref, watch } from "vue";
import { useRoute } from "vue-router";
import { language, setLanguage, t } from "../composables/i18n.js";
import BrandMark from "./BrandMark.vue";

const route = useRoute();
const menuOpen = ref(false);
const scrolled = ref(false);

const links = computed(() => [
  { to: "/", name: "accueil", label: t("Accueil", "Home") },
  { to: "/a-propos", name: "apropos", label: t("À propos", "About") },
  { to: "/actualites", name: "actualites", label: t("Actualités", "News") },
  { to: "/evenements", name: "evenements", label: t("Événements", "Events") },
  { to: "/souvenirs", name: "souvenirs", label: t("Souvenirs", "Memories") },
  { to: "/dons", name: "dons", label: t("Faire un don", "Donate") }
]);

const activeSection = computed(() => route.meta.section || route.name);

watch(() => route.fullPath, () => { menuOpen.value = false; });

function onScroll() { scrolled.value = window.scrollY > 12; }
onMounted(() => { onScroll(); window.addEventListener("scroll", onScroll, { passive: true }); });
onBeforeUnmount(() => window.removeEventListener("scroll", onScroll));
</script>

<template>
  <header class="site-header" :class="{ 'is-scrolled': scrolled }">
    <RouterLink class="brand" to="/" :aria-label="t('Accueil', 'Home')">
      <BrandMark />
      <span class="brand-name">Redemptoris Mater<small>{{ t("Chœur des petits chanteurs", "Children's Choir") }}</small></span>
    </RouterLink>
    <button class="menu-toggle" :class="{ open: menuOpen }" type="button" :aria-label="t('Ouvrir le menu', 'Open menu')" :aria-expanded="String(menuOpen)" @click="menuOpen = !menuOpen">
      <span></span><span></span><span></span>
    </button>
    <nav class="main-nav" :class="{ open: menuOpen }" :aria-label="t('Navigation principale', 'Main navigation')">
      <RouterLink v-for="link in links" :key="link.name" :to="link.to" :class="{ active: activeSection === link.name }">{{ link.label }}</RouterLink>
      <label class="language-switch"><span>{{ t("Langue", "Language") }}</span>
        <select :value="language" :aria-label="t('Langue du site', 'Site language')" @change="setLanguage($event.target.value)">
          <option value="fr">Français</option>
          <option value="en">English</option>
        </select>
      </label>
    </nav>
  </header>
</template>
