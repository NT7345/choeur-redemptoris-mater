<script setup>
import { ref } from "vue";
import { request } from "../composables/api.js";
import TicketSummary from "./TicketSummary.vue";
import EventAdmin from "./EventAdmin.vue";
import NewsAdmin from "./NewsAdmin.vue";
import PhotosAdmin from "./PhotosAdmin.vue";
import ScannerAdmin from "./ScannerAdmin.vue";
import TicketsAdmin from "./TicketsAdmin.vue";
import DonationsAdmin from "./DonationsAdmin.vue";
import AccountsAdmin from "./AccountsAdmin.vue";
import BrandingAdmin from "./BrandingAdmin.vue";
import PracticeInfoAdmin from "./PracticeInfoAdmin.vue";

const props = defineProps({ user: { type: Object, required: true } });
const emit = defineEmits(["logout"]);

const tabs = [
  { id: "events", label: "Événements", component: EventAdmin },
  { id: "news", label: "Actualités", component: NewsAdmin },
  { id: "photos", label: "Photos du chœur", component: PhotosAdmin },
  { id: "scanner", label: "Scanner", component: ScannerAdmin },
  { id: "tickets", label: "Billets", component: TicketsAdmin },
  { id: "donations", label: "Dons", component: DonationsAdmin },
  { id: "accounts", label: "Admins", component: AccountsAdmin },
  { id: "practice", label: "Infos pratiques", component: PracticeInfoAdmin },
  { id: "branding", label: "Identité", component: BrandingAdmin }
];
const active = ref("events");
const summaryKey = ref(0);

function refreshSummary() { summaryKey.value++; }

async function logout() {
  try { await request("/api/admin/logout", { method: "POST" }); }
  finally { emit("logout"); }
}
</script>

<template>
  <div>
    <div class="admin-dashboard-heading">
      <div><div class="section-label"><span>Outils du chœur</span></div><h1>Bonjour, {{ props.user?.name || "équipe" }}.</h1></div>
      <button class="admin-link" type="button" @click="logout">Déconnexion</button>
    </div>
    <TicketSummary :key="summaryKey" />
    <div class="admin-tabs" role="tablist">
      <button v-for="tab in tabs" :key="tab.id" type="button" role="tab" :aria-selected="String(active === tab.id)" :class="{ active: active === tab.id }" @click="active = tab.id; refreshSummary()">{{ tab.label }}</button>
    </div>
    <Transition name="slide-fade" mode="out-in">
      <component :is="tabs.find(tab => tab.id === active).component" :key="active" :user="props.user" @changed="refreshSummary" />
    </Transition>
  </div>
</template>
