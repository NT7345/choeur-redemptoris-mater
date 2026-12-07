<script setup>
import { onMounted, reactive, ref } from "vue";
import { request } from "../composables/api.js";
import { showToast } from "../composables/toast.js";

defineOptions({ inheritAttrs: false });
const props = defineProps({ user: { type: Object, default: null } });
defineEmits(["changed"]);

const accounts = ref([]);
const error = ref("");
const form = reactive({ name: "", email: "", password: "" });
const formKey = ref(0);
const submitting = ref(false);

async function load() {
  try { accounts.value = await request("/api/admin/accounts"); error.value = ""; }
  catch (loadError) { error.value = loadError.message; }
}
onMounted(load);

async function submit() {
  submitting.value = true;
  try {
    await request("/api/admin/accounts", { method: "POST", body: JSON.stringify(form) });
    Object.assign(form, { name: "", email: "", password: "" });
    formKey.value++;
    await load();
    showToast("Compte administrateur créé.");
  } catch (submitError) {
    showToast(submitError.message);
  } finally {
    submitting.value = false;
  }
}

async function remove(account) {
  if (!confirm("Supprimer ce compte administrateur ?")) return;
  try {
    await request(`/api/admin/accounts/${encodeURIComponent(account.id)}`, { method: "DELETE" });
    await load();
  } catch (removeError) { showToast(removeError.message); }
}
</script>

<template>
  <div>
    <p class="dialog-intro">Chaque membre de l’équipe utilise son propre compte. Les mots de passe doivent contenir au moins 12 caractères.</p>
    <form :key="formKey" class="admin-form" @submit.prevent="submit">
      <label>Nom<input v-model="form.name" maxlength="100" required /></label>
      <label>Adresse e-mail<input v-model="form.email" type="email" maxlength="254" required /></label>
      <label class="full">Mot de passe temporaire<input v-model="form.password" type="password" minlength="12" maxlength="256" autocomplete="new-password" required /></label>
      <button class="button button-gold" type="submit" :disabled="submitting">Créer le compte administrateur <span>→</span></button>
    </form>
    <p v-if="error" class="form-error">{{ error }}</p>
    <TransitionGroup name="list" tag="div" class="admin-list">
      <div v-for="account in accounts" :key="account.id" class="admin-list-item">
        <span>{{ account.name }}<small>{{ account.email }}</small></span>
        <span class="admin-list-actions">
          <strong v-if="account.id === props.user?.id">Votre compte</strong>
          <button v-else type="button" @click="remove(account)">Supprimer</button>
        </span>
      </div>
    </TransitionGroup>
  </div>
</template>
