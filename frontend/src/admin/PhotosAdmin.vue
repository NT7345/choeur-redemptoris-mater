<script setup>
import { ref } from "vue";
import { request, uploadImage } from "../composables/api.js";
import { site, loadContent } from "../composables/content.js";
import { showToast } from "../composables/toast.js";

defineOptions({ inheritAttrs: false });
defineEmits(["changed"]);

const files = ref([]);
const previews = ref([]);
const submitting = ref(false);
const formKey = ref(0);

function onFiles(event) {
  files.value = [...event.target.files];
  previews.value = files.value.map(file => ({ name: file.name, url: URL.createObjectURL(file) }));
}

async function submit() {
  if (files.value.length > 20) {
    showToast("Ajoutez au maximum 20 photos à la fois.");
    return;
  }
  submitting.value = true;
  try {
    for (const file of files.value) {
      const imageUrl = await uploadImage(file);
      await request("/api/admin/choir-photos", { method: "POST", body: JSON.stringify({ imageUrl }) });
    }
    await loadContent();
    files.value = [];
    previews.value = [];
    formKey.value++;
    showToast("Photos du chœur ajoutées.");
  } catch (error) {
    showToast(error.message);
  } finally {
    submitting.value = false;
  }
}

async function remove(photo) {
  if (!confirm("Supprimer cette photo du chœur ?")) return;
  try {
    await request(`/api/admin/choir-photos/${encodeURIComponent(photo.id)}`, { method: "DELETE" });
    await loadContent();
  } catch (error) { showToast(error.message); }
}
</script>

<template>
  <div>
    <p class="dialog-intro">Ajoutez des photos du chœur. Elles apparaîtront dans l’arche animée de l’accueil, dans la galerie d’accueil et dans la page « À propos ».</p>
    <form :key="formKey" class="admin-form" @submit.prevent="submit">
      <label class="full">Photos du chœur · JPG, PNG ou WebP, 12 Mo maximum par photo<input type="file" accept="image/png,image/jpeg,image/webp" multiple required @change="onFiles" /></label>
      <div class="image-preview news-image-preview full">
        <template v-if="previews.length"><img v-for="preview in previews" :key="preview.url" :src="preview.url" :alt="`Aperçu de ${preview.name}`" /></template>
        <span v-else>Aucune photo sélectionnée.</span>
      </div>
      <button class="button button-gold" type="submit" :disabled="submitting">Ajouter les photos <span>→</span></button>
    </form>
    <TransitionGroup name="list" tag="div" class="admin-photo-grid">
      <p v-if="!(site.choirPhotos || []).length" key="empty" class="empty-state">Aucune photo du chœur n’a encore été ajoutée.</p>
      <figure v-for="photo in site.choirPhotos || []" :key="photo.id" class="admin-photo-item">
        <img :src="photo.imageUrl" alt="Photo du chœur" />
        <button type="button" class="admin-secondary" @click="remove(photo)">Supprimer</button>
      </figure>
    </TransitionGroup>
  </div>
</template>
