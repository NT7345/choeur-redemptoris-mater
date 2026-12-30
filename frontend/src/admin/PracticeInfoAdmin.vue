<script setup>
import { reactive, ref } from "vue";
import { request } from "../composables/api.js";
import { site, loadContent } from "../composables/content.js";
import { showToast } from "../composables/toast.js";

// Lieu et horaires des répétitions, affichés dans la page « À propos ».
defineOptions({ inheritAttrs: false });
const emit = defineEmits(["changed"]);

const form = reactive({
  practiceLocation: site.practiceLocation || "",
  rehearsalSchedule: site.rehearsalSchedule || "",
  socialLinks: {
    facebook: site.socialLinks?.facebook || "",
    instagram: site.socialLinks?.instagram || "",
    youtube: site.socialLinks?.youtube || "",
    tiktok: site.socialLinks?.tiktok || ""
  }
});
const busy = ref(false);

async function submit() {
  busy.value = true;
  try {
    await request("/api/admin/choir-info", { method: "POST", body: JSON.stringify(form) });
    await loadContent();
    emit("changed");
    showToast("Informations pratiques et liens sociaux enregistrés.");
  } catch (error) {
    showToast(error.message);
  } finally {
    busy.value = false;
  }
}
</script>

<template>
  <div>
    <p class="dialog-intro">Ces informations sont affichées dans la page « À propos ». Le lien Google Maps est généré automatiquement à partir du lieu. Les liens de réseaux sociaux initiaux sont des exemples à remplacer par les pages officielles du chœur.</p>
    <form class="admin-form" @submit.prevent="submit">
      <label class="full">Lieu des répétitions
        <input v-model="form.practiceLocation" maxlength="500" placeholder="Goma, Paroisse Bienheureuse Anuarite, Lycée Sainte Ursule" />
      </label>
      <label class="full">Programme hebdomadaire
        <textarea v-model="form.rehearsalSchedule" maxlength="2000" rows="4" placeholder="Mercredi 15H-17H&#10;Samedi 15H-17H30"></textarea>
        <span class="field-help">Une séance par ligne. Les retours à la ligne seront conservés sur le site.</span>
      </label>
      <label>Facebook
        <input v-model="form.socialLinks.facebook" type="url" maxlength="500" placeholder="https://www.facebook.com/votre-page" />
      </label>
      <label>Instagram
        <input v-model="form.socialLinks.instagram" type="url" maxlength="500" placeholder="https://www.instagram.com/votre-compte" />
      </label>
      <label>YouTube
        <input v-model="form.socialLinks.youtube" type="url" maxlength="500" placeholder="https://www.youtube.com/@votre-chaine" />
      </label>
      <label>TikTok
        <input v-model="form.socialLinks.tiktok" type="url" maxlength="500" placeholder="https://www.tiktok.com/@votre-compte" />
      </label>
      <button class="button button-gold" type="submit" :disabled="busy">Enregistrer les informations <span>→</span></button>
    </form>
  </div>
</template>
