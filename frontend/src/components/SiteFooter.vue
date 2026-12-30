<script setup>
import { t } from "../composables/i18n.js";
import BrandMark from "./BrandMark.vue";

const year = new Date().getFullYear();
</script>

<template>
  <footer class="site-footer">
    <RouterLink class="brand brand-footer" to="/">
      <BrandMark />
      <span class="brand-name">Redemptoris Mater<small>{{ t("Chœur des petits chanteurs", "Children's Choir") }}</small></span>
    </RouterLink>
    <span class="footer-motto">{{ t("La musique nous unit.", "Music brings us together.") }}</span>
    <RouterLink class="admin-link" to="/admin">{{ t("Connexion administrateur", "Administrator login") }}</RouterLink>
    <RouterLink class="admin-link" to="/contact">{{ t("Contact / assistance", "Contact / support") }}</RouterLink>
    <span class="copyright">© {{ year }} · {{ t("Tous en harmonie", "Together in harmony") }}</span>
  </footer>
</template>
