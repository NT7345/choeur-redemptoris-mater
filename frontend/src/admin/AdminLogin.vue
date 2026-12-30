<script setup>
import { reactive, ref } from "vue";
import { request } from "../composables/api.js";
import { site } from "../composables/content.js";

const emit = defineEmits(["login"]);
const form = reactive({ email: "", password: "" });
const error = ref("");
const submitting = ref(false);

async function submit() {
  submitting.value = true;
  error.value = "";
  try {
    emit("login", await request("/api/admin/login", { method: "POST", body: JSON.stringify(form) }));
  } catch (loginError) {
    error.value = loginError.message;
  } finally {
    submitting.value = false;
  }
}
</script>

<template>
  <div class="admin-login-card">
    <div class="section-label"><span>Espace sécurisé</span></div>
    <h1>Connexion<br /><em>administrateur.</em></h1>
    <p class="dialog-intro">Connectez-vous pour gérer le site du chœur.</p>
    <div v-if="site.developmentMode" class="demo-banner">Compte local de démonstration : <strong>admin@redemptorismater.local</strong> · Mot de passe <strong>chorale-demo</strong>. Configurez CHOIR_ADMIN_PASSWORD en production.</div>
    <form class="form-grid" @submit.prevent="submit">
      <label>Adresse e-mail<input v-model="form.email" type="email" autocomplete="username" required /></label>
      <label>Mot de passe<input v-model="form.password" type="password" autocomplete="current-password" required /></label>
      <p class="form-error" role="alert">{{ error }}</p>
      <button class="button button-gold" type="submit" :disabled="submitting">Se connecter <span>→</span></button>
    </form>
  </div>
</template>
