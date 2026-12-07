<script setup>
import { ref } from "vue";
import { request, uploadImage } from "../composables/api.js";
import { site, loadContent } from "../composables/content.js";
import { showToast } from "../composables/toast.js";

defineOptions({ inheritAttrs: false });
defineEmits(["changed"]);

const file = ref(null);
const preview = ref("");
const formKey = ref(0);

function onFile(event) {
  file.value = event.target.files[0] || null;
  preview.value = file.value ? URL.createObjectURL(file.value) : "";
}

async function submit() {
  try {
    if (!file.value) throw new Error("Choisissez le fichier du logo avant de l’envoyer.");
    const logoUrl = await uploadImage(file.value);
    await request("/api/admin/branding", { method: "POST", body: JSON.stringify({ logoUrl }) });
    await loadContent();
    file.value = null;
    preview.value = "";
    formKey.value++;
    showToast("Logo mis à jour.");
  } catch (error) { showToast(error.message); }
}

async function removeLogo() {
  try {
    await request("/api/admin/branding", { method: "POST", body: JSON.stringify({ logoUrl: "" }) });
    await loadContent();
  } catch (error) { showToast(error.message); }
}
</script>

<template>
  <div>
    <p class="dialog-intro">Remplacez le monogramme provisoire par le logo officiel du chœur. Un fichier image PNG, JPG ou WebP de moins de 5 Mo est accepté.</p>
    <form :key="formKey" class="admin-form" @submit.prevent="submit">
      <label class="full">Logo du chœur<input type="file" accept="image/png,image/jpeg,image/webp" @change="onFile" /></label>
      <div class="image-preview full">
        <img v-if="preview" :src="preview" alt="Aperçu de l’image sélectionnée" />
        <img v-else-if="site.logoUrl" :src="site.logoUrl" alt="Logo actuel" />
        <span v-else>Monogramme provisoire RM.</span>
      </div>
      <button class="button button-gold" type="submit">Mettre à jour le logo <span>→</span></button>
      <button v-if="site.logoUrl" class="admin-secondary" type="button" @click="removeLogo">Réutiliser le monogramme RM</button>
    </form>
    <p class="dialog-intro">Contact WhatsApp du chœur : +{{ site.whatsapp }}. Pour le changer, modifiez la variable CHOIR_WHATSAPP avant de lancer le serveur.</p>
  </div>
</template>
