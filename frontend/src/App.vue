<script setup>
import { computed, onMounted, ref } from "vue";
import { useRoute } from "vue-router";
import WelcomeScreen from "./components/WelcomeScreen.vue";
import SiteHeader from "./components/SiteHeader.vue";
import SiteFooter from "./components/SiteFooter.vue";
import BookingDialog from "./components/BookingDialog.vue";
import ToastHost from "./components/ToastHost.vue";
import ScrollProgress from "./components/ScrollProgress.vue";
import PinnedBanner from "./components/PinnedBanner.vue";
import { loadContent } from "./composables/content.js";
import { resumePendingPayment } from "./composables/booking.js";

const welcomeActive = ref(false);
const route = useRoute();
const isAdminRoute = computed(() => route.name === "admin");

onMounted(async () => {
  if (isAdminRoute.value) return;
  await loadContent();
  setTimeout(resumePendingPayment, 1000);
});
</script>

<template>
  <WelcomeScreen v-if="!isAdminRoute" @active="welcomeActive = $event" />
  <ScrollProgress v-if="!isAdminRoute" />
  <SiteHeader v-if="!isAdminRoute" :inert="welcomeActive || undefined" />
  <PinnedBanner v-if="!isAdminRoute" :inert="welcomeActive || undefined" />
  <main :inert="!isAdminRoute && welcomeActive || undefined">
    <RouterView v-slot="{ Component, route }">
      <Transition name="page" mode="out-in">
        <component :is="Component" :key="route.path" />
      </Transition>
    </RouterView>
  </main>
  <SiteFooter v-if="!isAdminRoute" :inert="welcomeActive || undefined" />
  <BookingDialog v-if="!isAdminRoute" />
  <ToastHost />
</template>
