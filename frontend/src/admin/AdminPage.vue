<script setup>
import { onMounted, ref } from "vue";
import { t } from "../composables/i18n.js";
import { request } from "../composables/api.js";
import { loadContent } from "../composables/content.js";
import AdminLogin from "./AdminLogin.vue";
import AdminDashboard from "./AdminDashboard.vue";

const user = ref(null);
const checking = ref(true);

onMounted(async () => {
  await loadContent();
  try {
    user.value = await request("/api/admin/me");
  } catch {
    user.value = null;
  } finally {
    checking.value = false;
  }
});
</script>

<template>
  <div class="page">
    <section class="section admin-page">
      <RouterLink class="underlined-link" to="/">{{ t("← Retour au site public", "← Back to the public site") }}</RouterLink>
      <div class="admin-page-content">
        <p v-if="checking" class="empty-state shimmer">Chargement…</p>
        <Transition v-else name="slide-fade" mode="out-in">
          <AdminDashboard v-if="user" :key="user.id" :user="user" @logout="user = null" />
          <AdminLogin v-else @login="user = $event" />
        </Transition>
      </div>
    </section>
  </div>
</template>
