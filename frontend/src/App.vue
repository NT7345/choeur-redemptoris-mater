<script setup>
import { onMounted, ref } from "vue";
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

onMounted(async () => {
  await loadContent();
  setTimeout(resumePendingPayment, 1000);
});
</script>

<template>
  <WelcomeScreen @active="welcomeActive = $event" />
  <ScrollProgress />
  <SiteHeader :inert="welcomeActive || undefined" />
  <PinnedBanner :inert="welcomeActive || undefined" />
  <main :inert="welcomeActive || undefined">
    <RouterView v-slot="{ Component, route }">
      <Transition name="page" mode="out-in">
        <component :is="Component" :key="route.path" />
      </Transition>
    </RouterView>
  </main>
  <SiteFooter :inert="welcomeActive || undefined" />
  <BookingDialog />
  <ToastHost />
</template>
