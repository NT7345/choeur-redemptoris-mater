<script setup>
import { computed } from "vue";
import { t } from "../composables/i18n.js";
import { whatsappUrl } from "../composables/content.js";

const topics = computed(() => [
  { icon: "🎟", title: t("Une réservation", "A booking"), text: t("Un billet introuvable, un paiement en attente ? Donnez-nous votre référence de réservation.", "A missing ticket or a pending payment? Send us your booking reference.") },
  { icon: "♪", title: t("Rejoindre le chœur", "Joining the choir"), text: t("Votre enfant aime chanter ? Écrivez-nous pour connaître les modalités.", "Does your child love to sing? Message us to learn how to join.") },
  { icon: "✳", title: t("Inviter le chœur", "Inviting the choir"), text: t("Une célébration, un événement ? Parlons-en ensemble.", "A celebration or an event? Let's talk about it.") }
]);
</script>

<template>
  <div class="page">
    <section class="section contact-page">
      <div class="section-label" v-reveal><span>{{ t("Nous sommes à votre écoute", "We are here to help") }}</span></div>
      <h2 v-reveal>{{ t("Une question ?", "Have a question?") }}<br /><em>{{ t("Écrivez-nous.", "Get in touch.") }}</em></h2>
      <p v-reveal>{{ t("Un problème avec votre réservation ou une question sur un concert ? Contactez directement l’équipe du chœur sur WhatsApp.", "Having trouble with your booking or have a question about a concert? Contact the choir team directly on WhatsApp.") }}</p>
      <div class="contact-topics" v-reveal:stagger>
        <article v-for="topic in topics" :key="topic.title" class="contact-topic">
          <span aria-hidden="true">{{ topic.icon }}</span>
          <h3>{{ topic.title }}</h3>
          <p>{{ topic.text }}</p>
        </article>
      </div>
      <a class="button button-gold button-shine" :href="whatsappUrl" target="_blank" rel="noopener noreferrer" v-reveal>{{ t("Écrire au chœur sur WhatsApp", "Message the choir on WhatsApp") }} <span>↗</span></a>
    </section>
  </div>
</template>
