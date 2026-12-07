<script setup>
import { computed, reactive, ref } from "vue";
import { t } from "../composables/i18n.js";
import { site, whatsappUrl } from "../composables/content.js";
import { request } from "../composables/api.js";

const type = ref(null);           // "gift" | "pledge" | null
const done = ref(false);
const submitting = ref(false);
const error = ref("");
const today = new Date().toISOString().slice(0, 10);
const form = reactive({ name: "", email: "", phoneNumber: "", amount: "", dueDate: "", paymentMethod: "", transferReference: "" });

const isPledge = computed(() => type.value === "pledge");
const methods = computed(() => {
  const details = site.donationPaymentDetails || {};
  return [
    { id: "mobile-money", label: "Mobile Money", details: details.mobileMoney },
    { id: "bank-transfer", label: t("Virement bancaire", "Bank transfer"), details: details.bankTransfer }
  ].filter(method => typeof method.details === "string" && method.details.trim());
});
const selectedMethod = computed(() => methods.value.find(method => method.id === form.paymentMethod));

const impact = computed(() => [
  { icon: "♪", text: t("les répétitions", "rehearsals") },
  { icon: "✝", text: t("les messes", "masses") },
  { icon: "✳", text: t("les concerts", "concerts") }
]);

function choose(value) {
  type.value = value;
  done.value = false;
  error.value = "";
  Object.assign(form, { name: "", email: "", phoneNumber: "", amount: "", dueDate: "", paymentMethod: "", transferReference: "" });
}

function reset() {
  type.value = null;
  done.value = false;
}

async function submit() {
  submitting.value = true;
  error.value = "";
  try {
    await request("/api/donations", {
      method: "POST",
      body: JSON.stringify({
        type: type.value,
        name: form.name,
        email: form.email,
        phoneNumber: form.phoneNumber,
        amount: Number(form.amount),
        dueDate: form.dueDate || null,
        paymentMethod: form.paymentMethod || null,
        transferReference: form.transferReference || null
      })
    });
    done.value = true;
  } catch (requestError) {
    error.value = requestError.message;
  } finally {
    submitting.value = false;
  }
}
</script>

<template>
  <div class="page">
    <section class="section donations-page">
      <div class="section-label" v-reveal><span>05</span> <span>{{ t("Soutenir le chœur", "Support the choir") }}</span></div>
      <div class="donation-heading" v-reveal>
        <div>
          <h2>{{ t("Votre générosité fait", "Your generosity helps") }}<br /><em>{{ t("grandir nos voix.", "our voices grow.") }}</em></h2>
          <p>{{ t("Choisissez de faire un don maintenant ou de vous engager à donner avant une date qui vous convient.", "Choose to make a donation now or pledge to give by a date that works for you.") }}</p>
        </div>
        <span class="donation-mark" aria-hidden="true">✳</span>
      </div>

      <ul class="impact-list" v-reveal:stagger>
        <li v-for="item in impact" :key="item.text"><span aria-hidden="true">{{ item.icon }}</span>{{ t("Vous soutenez", "You support") }} {{ item.text }}</li>
      </ul>

      <div class="donation-choice-grid" role="group" :aria-label="t('Choisissez votre type de don', 'Choose your donation type')" v-reveal:stagger>
        <button class="donation-choice" :class="{ selected: type === 'gift' }" type="button" :aria-pressed="String(type === 'gift')" @click="choose('gift')">
          <span class="donation-choice-number">01</span><strong>{{ t("Faire un don", "Make a donation") }}</strong>
          <small>{{ t("J'ai déjà effectué mon transfert", "I have already made my transfer") }}</small><span class="donation-choice-arrow" aria-hidden="true">→</span>
        </button>
        <button class="donation-choice" :class="{ selected: type === 'pledge' }" type="button" :aria-pressed="String(type === 'pledge')" @click="choose('pledge')">
          <span class="donation-choice-number">02</span><strong>{{ t("Souscrire un don", "Pledge a donation") }}</strong>
          <small>{{ t("Je m'engage à donner avant une date choisie", "I pledge to give by a date I choose") }}</small><span class="donation-choice-arrow" aria-hidden="true">→</span>
        </button>
      </div>

      <div aria-live="polite">
        <Transition name="slide-fade" mode="out-in">
          <div v-if="done" key="done" class="donation-success" role="status">
            <svg class="success-check" viewBox="0 0 52 52" aria-hidden="true"><circle cx="26" cy="26" r="24" /><path d="M15 27 l7 7 l15 -16" /></svg>
            <h3>{{ t("Merci pour votre générosité.", "Thank you for your generosity.") }}</h3>
            <p>{{ isPledge
              ? t("Votre engagement de don a bien été enregistré.", "Your donation pledge has been recorded.")
              : t("Votre déclaration de don a bien été envoyée. Le chœur vérifiera le transfert.", "Your donation details have been sent. The choir will verify the transfer.") }}</p>
            <button class="donation-back" type="button" @click="reset">{{ t("Faire un autre don", "Make another donation") }}</button>
          </div>

          <div v-else-if="type === 'gift' && !methods.length" key="notice" class="donation-notice" role="status">
            <strong>{{ t("Les coordonnées de paiement ne sont pas encore disponibles.", "Payment details are not available yet.") }}</strong>
            <p>{{ t("Vous pouvez souscrire un engagement ou contacter le chœur pour obtenir les coordonnées de transfert.", "You can make a pledge or contact the choir for transfer details.") }}</p>
            <a class="button button-gold" :href="whatsappUrl" target="_blank" rel="noopener noreferrer">{{ t("Demander les coordonnées", "Request payment details") }} <span aria-hidden="true">↗</span></a>
          </div>

          <div v-else-if="type" :key="type" class="donation-form-card">
            <div class="donation-form-heading">
              <div><span class="section-label">{{ isPledge ? t("Engagement de don", "Donation pledge") : t("Don effectué", "Donation sent") }}</span>
                <h3>{{ isPledge ? t("Votre engagement", "Your pledge") : t("Vos coordonnées d'expéditeur", "Your sender details") }}</h3></div>
              <button class="donation-back" type="button" @click="reset">{{ t("Changer de choix", "Change choice") }}</button>
            </div>
            <p class="donation-form-intro">{{ isPledge
              ? t("Indiquez le montant que vous souhaitez donner et la date limite à laquelle vous pensez pouvoir le verser.", "Enter the amount you plan to give and the deadline by which you expect to pay.")
              : t("Après avoir envoyé votre don au compte indiqué, renseignez ces informations pour que l'équipe puisse identifier votre transfert.", "After sending your donation to the account shown, enter these details so the team can identify your transfer.") }}</p>
            <p class="donation-privacy">{{ t("Vos coordonnées seront consultées uniquement par l'équipe administratrice pour le suivi du don.", "Your contact details will only be accessed by the choir's administrators to track the donation.") }}</p>
            <form class="donation-form" @submit.prevent="submit">
              <label>{{ t("Nom complet", "Full name") }}<input v-model="form.name" autocomplete="name" maxlength="100" required /></label>
              <label>{{ t("Adresse e-mail", "Email address") }}<input v-model="form.email" type="email" autocomplete="email" maxlength="254" required /></label>
              <label>{{ t("Téléphone", "Phone number") }}<input v-model="form.phoneNumber" type="tel" autocomplete="tel" inputmode="tel" maxlength="40" placeholder="+243…" required /></label>
              <label>{{ t("Montant (USD)", "Amount (USD)") }}<input v-model="form.amount" type="number" min="0.01" max="10000000" step="0.01" inputmode="decimal" required /></label>
              <label v-if="isPledge">{{ t("Date butoir", "Deadline") }}<input v-model="form.dueDate" type="date" :min="today" required /></label>
              <template v-else>
                <label>{{ t("Moyen de paiement", "Payment method") }}
                  <select v-model="form.paymentMethod" required>
                    <option value="">{{ t("Choisir un moyen", "Choose a method") }}</option>
                    <option v-for="method in methods" :key="method.id" :value="method.id">{{ method.label }}</option>
                  </select>
                </label>
                <Transition name="slide-fade">
                  <div v-if="selectedMethod" class="donation-payment-details"><strong>{{ selectedMethod.label }}</strong><p>{{ selectedMethod.details }}</p></div>
                </Transition>
                <label class="full">{{ t("Référence du transfert (facultatif)", "Transfer reference (optional)") }}
                  <input v-model="form.transferReference" maxlength="120" autocomplete="off" :placeholder="t('Numéro de transaction ou référence', 'Transaction number or reference')" />
                </label>
              </template>
              <p class="donation-form-error full" role="alert">{{ error }}</p>
              <button class="button button-gold donation-submit" type="submit" :disabled="submitting">{{ isPledge ? t("Enregistrer mon engagement", "Record my pledge") : t("Envoyer les détails du don", "Send donation details") }} <span aria-hidden="true">→</span></button>
            </form>
          </div>
        </Transition>
      </div>
    </section>
  </div>
</template>
