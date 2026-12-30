<script setup>
import { reactive, ref, nextTick } from "vue";
import { request, uploadImage, uploadAudio } from "../composables/api.js";
import { site, loadContent } from "../composables/content.js";
import { formatDate, safeAudioUrl } from "../composables/format.js";
import { showToast } from "../composables/toast.js";
import LocationPicker from "./LocationPicker.vue";

defineOptions({ inheritAttrs: false });
const emit = defineEmits(["changed"]);

const defaultCategories = () => [
  { id: "", name: "Adulte", price: 12, capacity: 70, color: "#782b40" },
  { id: "", name: "Enfant", price: 6, capacity: 35, color: "#c29a55" },
  { id: "", name: "Soutien", price: 20, capacity: 15, color: "#314d40" }
];

const editing = ref(null);
const formKey = ref(0);
const form = reactive({});
const imageFile = ref(null);
const audioFile = ref(null);
const imagePreview = ref("");
const submitting = ref(false);
const formTop = ref(null);

function toLocalInput(date) {
  const value = new Date(date);
  return new Date(value.getTime() - value.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

function reset(event = null) {
  editing.value = event;
  Object.assign(form, {
    id: event?.id || "",
    title: event?.title || "",
    date: event ? toLocalInput(event.date) : "",
    venue: event?.venue || "",
    address: event?.address || "",
    latitude: event?.latitude ?? null,
    longitude: event?.longitude ?? null,
    description: event?.description || "",
    imageUrl: event?.imageUrl || "",
    audioUrl: event?.audioUrl || "",
    galleryUrl: event?.galleryUrl || "",
    isPinned: Boolean(event?.isPinned),
    categories: event?.categories?.length
      ? event.categories.map(category => ({ ...category, color: /^#[0-9a-f]{6}$/i.test(category.color || "") ? category.color : "#782b40" }))
      : defaultCategories()
  });
  imageFile.value = null;
  audioFile.value = null;
  imagePreview.value = event?.imageUrl || "";
  formKey.value++;
}
reset();

async function edit(event) {
  reset(event);
  await nextTick();
  formTop.value?.scrollIntoView({ behavior: "smooth", block: "start" });
}

function onImage(event) {
  imageFile.value = event.target.files[0] || null;
  if (imageFile.value) imagePreview.value = URL.createObjectURL(imageFile.value);
}

function onAudio(event) {
  audioFile.value = event.target.files[0] || null;
}

function addCategory() {
  form.categories.push({ id: "", name: "", price: 0, capacity: 20, color: "#782b40" });
}

async function submit() {
  submitting.value = true;
  try {
    const address = (form.address || "").trim() || form.venue.trim();
    if (!address) throw new Error("Indiquez l’adresse du lieu ou sélectionnez un emplacement sur la carte.");
    if (!imageFile.value && !form.imageUrl) throw new Error("Ajoutez l’affiche du concert.");
    const imageUrl = imageFile.value ? await uploadImage(imageFile.value) : form.imageUrl;
    const audioUrl = audioFile.value ? await uploadAudio(audioFile.value) : form.audioUrl || "";
    const categories = form.categories.map(category => ({
      id: category.id || "",
      name: category.name,
      price: Number(category.price),
      capacity: Number(category.capacity),
      color: category.color
    }));
    const hasCoordinates = form.latitude !== null && form.latitude !== "" && form.longitude !== null && form.longitude !== "";
    await request("/api/admin/events", {
      method: "POST",
      body: JSON.stringify({
        id: form.id,
        title: form.title,
        date: new Date(form.date).toISOString(),
        venue: form.venue,
        address,
        latitude: hasCoordinates ? Number(form.latitude) : null,
        longitude: hasCoordinates ? Number(form.longitude) : null,
        description: form.description,
        galleryUrl: form.galleryUrl,
        isPinned: form.isPinned,
        capacity: categories.reduce((total, category) => total + category.capacity, 0),
        price: categories.length ? Math.min(...categories.map(category => category.price)) : 0,
        imageUrl,
        audioUrl,
        categories
      })
    });
    await loadContent();
    reset();
    emit("changed");
    showToast("Événement enregistré.");
  } catch (error) {
    showToast(error.message);
  } finally {
    submitting.value = false;
  }
}

async function remove(event) {
  if (!confirm("Supprimer cet événement ? Les billets déjà réservés resteront enregistrés.")) return;
  try {
    await request(`/api/admin/events/${encodeURIComponent(event.id)}`, { method: "DELETE" });
    await loadContent();
    if (editing.value?.id === event.id) reset();
    emit("changed");
  } catch (error) { showToast(error.message); }
}
</script>

<template>
  <div ref="formTop">
    <p class="dialog-intro">{{ editing ? "Modifiez l'affiche, le lieu, les catégories de billets ou ajoutez le lien des photos après le concert." : "Créez un concert, ajoutez son affiche et ses tarifs. Vous pourrez déposer le lien de la galerie après l'événement." }}</p>
    <form :key="formKey" class="admin-form" @submit.prevent="submit">
      <label class="full">Titre<input v-model="form.title" maxlength="120" required /></label>
      <label>Date et heure<input v-model="form.date" type="datetime-local" required /></label>
      <label>Nom du lieu<input v-model="form.venue" maxlength="200" required /></label>
      <LocationPicker v-model:address="form.address" v-model:latitude="form.latitude" v-model:longitude="form.longitude" v-model:venue="form.venue" class="full" />
      <label class="full">Description<textarea v-model="form.description" maxlength="1000" required></textarea></label>
      <label class="full">Affiche du concert · JPG, PNG ou WebP, 12 Mo maximum<input type="file" accept="image/png,image/jpeg,image/webp" @change="onImage" /></label>
      <div class="image-preview full"><img v-if="imagePreview" :src="imagePreview" alt="Aperçu de l’affiche" /><span v-else>Aucune affiche sélectionnée.</span></div>
      <label class="full">Musique de l’événement · MP3, AAC, OGG/Opus, M4A, WAV, FLAC ou AIFF ; 15 Mo maximum<input type="file" accept="audio/*,.mp3,.aac,.ogg,.oga,.opus,.m4a,.wav,.wave,.flac,.aiff,.aif,.aifc" @change="onAudio" /></label>
      <div class="full">
        <template v-if="safeAudioUrl(form.audioUrl)"><audio controls :src="form.audioUrl"></audio><span class="field-help">La musique se lancera à l’ouverture de la page détaillée, si le navigateur l’autorise.</span></template>
        <span v-else class="field-help">Facultatif. L’autoplay dépend des règles du navigateur du visiteur.</span>
      </div>
      <label class="full">Catégories et tarifs des billets · prix en USD</label>
      <TransitionGroup name="list" tag="div" class="ticket-category-editor full">
        <div v-for="(category, index) in form.categories" :key="category.id || `new-${index}`" class="ticket-category-row">
          <label>Nom<input v-model="category.name" maxlength="60" placeholder="Ex. Adulte" required /></label>
          <label>Prix (USD)<input v-model.number="category.price" type="number" min="0" max="100000" step="0.01" required /></label>
          <label>Places<input v-model.number="category.capacity" type="number" min="0" max="10000" required /></label>
          <label>Couleur<input v-model="category.color" type="color" /></label>
          <button class="remove-category" type="button" aria-label="Supprimer cette catégorie" @click="form.categories.splice(index, 1)">×</button>
        </div>
      </TransitionGroup>
      <button class="admin-secondary" type="button" @click="addCategory">+ Ajouter une catégorie</button>
      <label class="full">Lien de la galerie photo après le concert (facultatif)<input v-model="form.galleryUrl" type="url" placeholder="https://…" /></label>
      <label class="full pin-option">
        <span class="pin-toggle"><input v-model="form.isPinned" type="checkbox" /> 📌 Épingler cet événement sur le site</span>
        <span class="field-help">Une bannière en haut de toutes les pages mène directement à ce concert et à sa billetterie, et le lien court <strong>/concert</strong> l’ouvre directement (pratique pour WhatsApp). Un seul événement peut être épinglé : épingler celui-ci retire l’épingle des autres. La bannière disparaît d’elle-même une fois le concert passé.</span>
      </label>
      <button class="button button-gold" type="submit" :disabled="submitting">{{ editing ? "Enregistrer les modifications" : "Publier l’événement" }} <span>→</span></button>
      <button v-if="editing" class="admin-secondary" type="button" @click="reset()">Annuler la modification</button>
    </form>
    <TransitionGroup name="list" tag="div" class="admin-list">
      <div v-for="item in site.events" :key="item.id" class="admin-list-item">
        <span><strong v-if="item.isPinned" class="pinned-tag">📌 Épinglé</strong> {{ item.title }} · {{ formatDate(item.date) }}</span>
        <span class="admin-list-actions"><button type="button" @click="edit(item)">Modifier</button><button type="button" @click="remove(item)">Supprimer</button></span>
      </div>
    </TransitionGroup>
  </div>
</template>
