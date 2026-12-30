<script setup>
import { reactive, ref, nextTick } from "vue";
import { request, uploadImage } from "../composables/api.js";
import { site, loadContent, newsImages } from "../composables/content.js";
import { safeImageUrl } from "../composables/format.js";
import { showToast } from "../composables/toast.js";

defineOptions({ inheritAttrs: false });
const emit = defineEmits(["changed"]);

const editing = ref(null);
const formKey = ref(0);
const form = reactive({ id: "", title: "", body: "" });
const files = ref([]);
const previews = ref([]);
const existing = ref([]);
const submitting = ref(false);
const top = ref(null);

function reset(item = null) {
  editing.value = item;
  Object.assign(form, { id: item?.id || "", title: item?.title || "", body: item?.body || "" });
  existing.value = item ? newsImages(item).filter(safeImageUrl) : [];
  files.value = [];
  previews.value = [];
  formKey.value++;
}
reset();

async function edit(item) {
  reset(item);
  await nextTick();
  top.value?.scrollIntoView({ behavior: "smooth", block: "start" });
}

function onFiles(event) {
  files.value = [...event.target.files];
  previews.value = files.value.map(file => ({ name: file.name, url: URL.createObjectURL(file) }));
}

async function submit() {
  submitting.value = true;
  try {
    if (files.value.length > 10) throw new Error("Choisissez au maximum 10 photos pour une actualité.");
    const imageUrls = files.value.length ? await Promise.all(files.value.map(uploadImage)) : existing.value;
    if (!imageUrls.length) throw new Error("Ajoutez au moins une photo à l’actualité.");
    await request("/api/admin/news", {
      method: "POST",
      body: JSON.stringify({ ...form, imageUrls, imageUrl: imageUrls[0] })
    });
    await loadContent();
    reset();
    emit("changed");
    showToast("Actualité publiée.");
  } catch (error) {
    showToast(error.message);
  } finally {
    submitting.value = false;
  }
}

async function remove(item) {
  if (!confirm("Supprimer cette actualité ?")) return;
  try {
    await request(`/api/admin/news/${encodeURIComponent(item.id)}`, { method: "DELETE" });
    await loadContent();
    if (editing.value?.id === item.id) reset();
  } catch (error) { showToast(error.message); }
}
</script>

<template>
  <div ref="top">
    <p class="dialog-intro">Publiez une actualité avec jusqu’à 10 photos JPG, PNG ou WebP (12 Mo maximum par photo).</p>
    <form :key="formKey" class="admin-form" @submit.prevent="submit">
      <label class="full">Titre<input v-model="form.title" maxlength="120" required /></label>
      <label class="full">Texte<textarea v-model="form.body" maxlength="1500" required></textarea></label>
      <label class="full">Photos · JPG, PNG ou WebP, jusqu’à 10 photos<input type="file" accept="image/png,image/jpeg,image/webp" multiple :required="!existing.length" @change="onFiles" /></label>
      <div class="image-preview news-image-preview full">
        <template v-if="previews.length"><img v-for="preview in previews" :key="preview.url" :src="preview.url" :alt="`Aperçu de ${preview.name}`" /></template>
        <template v-else-if="existing.length"><img v-for="url in existing" :key="url" :src="url" alt="Photo actuelle" /></template>
        <span v-else>Aucune photo sélectionnée.</span>
      </div>
      <button class="button button-gold" type="submit" :disabled="submitting">{{ editing ? "Enregistrer" : "Publier l’actualité" }} <span>→</span></button>
      <button v-if="editing" class="admin-secondary" type="button" @click="reset()">Annuler la modification</button>
    </form>
    <TransitionGroup name="list" tag="div" class="admin-list">
      <div v-for="item in site.news" :key="item.id" class="admin-list-item">
        <span>{{ item.title }}</span>
        <span class="admin-list-actions"><button type="button" @click="edit(item)">Modifier</button><button type="button" @click="remove(item)">Supprimer</button></span>
      </div>
    </TransitionGroup>
  </div>
</template>
