<script setup>
import { t } from "../composables/i18n.js";
import { sortedEvents, contentLoaded, contentError } from "../composables/content.js";
import { currencyRateLabel } from "../composables/format.js";
import EventCard from "../components/EventCard.vue";
</script>

<template>
  <div class="page">
    <section class="concert-section">
      <span v-for="n in 5" :key="n" class="concert-note" :style="{ '--n': n }" aria-hidden="true">{{ n % 2 ? "♪" : "♫" }}</span>
      <div class="concert-heading" v-reveal>
        <div><div class="section-label section-label-light"><span>03</span> <span>{{ t("À vos agendas", "Save the date") }}</span></div>
          <h2>{{ t("Des moments à", "Moments to") }}<br /><em>{{ t("vivre ensemble.", "share together.") }}</em></h2></div>
        <p>
          <span>{{ t("Retrouvez-nous en concert et réservez vos places en quelques clics.", "Join us at a concert and book your seats in just a few clicks.") }}</span>
          <span class="currency-note">{{ t(`Tarifs en USD · taux indicatif : ${currencyRateLabel()}.`, `Prices in USD · indicative rate: ${currencyRateLabel()}.`) }}</span>
        </p>
      </div>
      <div class="events-list">
        <div v-if="!contentLoaded" class="loading-card loading-dark shimmer">{{ t("Chargement des concerts…", "Loading concerts…") }}</div>
        <p v-else-if="contentError" class="empty-state empty-dark">{{ t("Les concerts n’ont pas pu être chargés.", "Concerts could not be loaded.") }} {{ contentError }}</p>
        <p v-else-if="!sortedEvents.length" class="empty-state empty-dark">{{ t("Aucun concert annoncé pour le moment. Revenez bientôt : de belles voix se préparent !", "No concerts have been announced yet. Check back soon: beautiful voices are getting ready!") }}</p>
        <div v-else class="events-stack" v-reveal:stagger>
          <EventCard v-for="event in sortedEvents" :key="event.id" :event="event" />
        </div>
      </div>
    </section>
  </div>
</template>
