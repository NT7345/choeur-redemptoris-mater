<script setup>
import { computed } from "vue";
import { t } from "../composables/i18n.js";
import { site, contentLoaded } from "../composables/content.js";
import { safeUrl } from "../composables/format.js";
import PhotoSlideshow from "../components/PhotoSlideshow.vue";

const years = new Date().getFullYear() - 2010;

// Lieu et horaires des répétitions (modifiables dans l'admin, onglet « Infos pratiques »).
const practiceLocation = computed(() => (site.practiceLocation || "").trim());
const rehearsalSchedule = computed(() => (site.rehearsalSchedule || "").trim());
const practiceMapUrl = computed(() =>
  `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(practiceLocation.value)}`);
const socialLinks = computed(() => [
  { name: "Facebook", mark: "f", url: site.socialLinks?.facebook },
  { name: "Instagram", mark: "ig", url: site.socialLinks?.instagram },
  { name: "YouTube", mark: "▶", url: site.socialLinks?.youtube },
  { name: "TikTok", mark: "♪", url: site.socialLinks?.tiktok }
].filter(item => item.url && safeUrl(item.url)));

const timeline = computed(() => [
  { year: "2010", title: t("Les premières voix", "The first voices"), text: t("Le chœur naît à la paroisse Bienheureuse Anuarite de Goma, porté par quelques enfants et leurs familles.", "The choir is born at the Blessed Anuarite parish in Goma, carried by a few children and their families.") },
  { year: t("Les années", "The years"), title: t("Des hauts et des bas", "Ups and downs"), text: t("Le chœur traverse des moments difficiles, mais tient bon, grâce à Dieu et à l’amour qui unit ses membres.", "The choir goes through hard times but holds firm, by the grace of God and the love that unites its members.") },
  { year: String(new Date().getFullYear()), title: t("Une grande famille", "A large family"), text: t(`Après ${years} années, le chœur compte plus de 200 chantres et continue d’exercer son ministère avec joie.`, `After ${years} years, the choir counts more than 200 singers and continues its ministry with joy.`) }
]);

const rhythm = computed(() => [
  { icon: "♪", title: t("Les répétitions", "Rehearsals"), text: t("Le cœur du travail : on y apprend les chants, on y corrige les voix, on y rit beaucoup.", "The heart of the work: learning songs, polishing voices, and laughing a lot.") },
  { icon: "✝", title: t("Les messes", "Masses"), text: t("Le chœur accompagne la liturgie et aide l’assemblée à prier par le chant.", "The choir supports the liturgy and helps the congregation pray through song.") },
  { icon: "✳", title: t("Les concerts", "Concerts"), text: t("Des rendez-vous ouverts à tous, pour partager notre musique au-delà de la paroisse.", "Events open to all, to share our music beyond the parish.") },
  { icon: "♥", title: t("Les rencontres", "Gatherings"), text: t("Des moments de fraternité qui font du chœur une véritable famille.", "Moments of fellowship that make the choir a true family.") }
]);
</script>

<template>
  <div class="page page-about">
    <section class="section intro-section">
      <div class="section-label" v-reveal><span>01</span> <span>{{ t("Notre chœur", "Our choir") }}</span></div>
      <div class="intro-content">
        <div v-reveal="'left'">
          <h2>{{ t("La musique est", "Music is") }}<br />{{ t("notre", "our") }} <em>{{ t("langue commune,", "common language,") }}</em></h2>
          <h2>{{ t("et le Christ", "and Christ") }}<br />{{ t("est notre", "is our") }} <em>{{ t("modèle.", "model.") }}</em></h2>
        </div>
        <div v-reveal="'right'">
          <p>{{ t("Des enfants, des familles et une passion partagée : le chant nous réunit, nous fait grandir et nous rapproche du Christ. Ici, chaque voix compte pour la gloire de Dieu, et chaque prestation devient une belle occasion de se retrouver et de Le louer.", "Children, families and a shared passion: singing brings us together, helps us grow and draws us closer to Christ. Here, every voice matters for the glory of God, and every performance is a wonderful opportunity to come together and praise Him.") }}</p>
          <RouterLink class="underlined-link" to="/actualites">{{ t("Suivre notre aventure", "Follow our journey") }} <span>↗</span></RouterLink>
        </div>
      </div>
    </section>

    <section class="section about-details">
      <div class="section-label" v-reveal><span>{{ t("Notre histoire", "Our story") }}</span></div>
      <article class="about-copy" v-reveal>
        <h2>{{ t("Un chœur, une famille,", "One choir, one family,") }}<br /><em>{{ t("une même passion.", "one shared passion.") }}</em></h2>
        <p>{{ t("Le Chœur des petits chanteurs Redemptoris Mater, qui œuvre à la paroisse Bienheureuse Anuarite, rassemble les voix des jeunes de tous les âges autour du chant, de la foi et du partage. Répétitions, rencontres, messes et concerts font vivre cette belle aventure collective. Au-delà de nos chants, nous sommes une famille qui se soutient et s’inspire mutuellement dans cette aventure artistique et spirituelle.", "The Redemptoris Mater Children's Choir, serving at the Blessed Anuarite parish, brings together young voices of all ages through singing, faith and fellowship. Rehearsals, gatherings, masses and concerts bring this wonderful shared journey to life. Beyond our songs, we are a family that supports and inspires one another on this artistic and spiritual journey.") }}</p>
      </article>
      <ol class="timeline" v-reveal:stagger>
        <li v-for="step in timeline" :key="step.title" class="timeline-step">
          <span class="timeline-year">{{ step.year }}</span>
          <div><h3>{{ step.title }}</h3><p>{{ step.text }}</p></div>
        </li>
      </ol>
    </section>

    <section class="section rhythm-section">
      <div class="section-heading" v-reveal>
        <div><div class="section-label"><span>02</span> <span>{{ t("La vie du chœur", "Life in the choir") }}</span></div>
          <h2>{{ t("Au rythme de", "To the rhythm of") }} <em>{{ t("nos journées.", "our days.") }}</em></h2></div>
      </div>
      <div class="pillars-grid" v-reveal:stagger>
        <article v-for="item in rhythm" :key="item.title" class="pillar-card">
          <span class="pillar-icon" aria-hidden="true">{{ item.icon }}</span>
          <h3>{{ item.title }}</h3>
          <p>{{ item.text }}</p>
        </article>
      </div>
    </section>

    <section class="section practice-info-section">
      <div class="section-heading" v-reveal>
        <div>
          <div class="section-label"><span>03</span> <span>{{ t("Informations pratiques", "Practical information") }}</span></div>
          <h2>{{ t("Retrouvons-nous", "Come and") }} <em>{{ t("en musique.", "sing with us.") }}</em></h2>
        </div>
        <span class="section-aside">{{ t("Lieu et horaires de nos répétitions", "Where and when we rehearse") }}</span>
      </div>
      <div class="practice-info-grid" v-reveal:stagger>
        <article class="practice-info-card">
          <span class="practice-info-icon" aria-hidden="true">⌖</span>
          <div class="section-label">{{ t("Lieu des répétitions", "Rehearsal venue") }}</div>
          <template v-if="practiceLocation">
            <p class="practice-info-value">{{ practiceLocation }}</p>
            <a class="practice-map-link" :href="practiceMapUrl" target="_blank" rel="noopener noreferrer">{{ t("Ouvrir dans Google Maps", "Open in Google Maps") }} <span aria-hidden="true">↗</span></a>
          </template>
          <p v-else class="empty-state">{{ contentLoaded ? t("Le lieu sera bientôt précisé.", "The venue will be announced soon.") : t("Chargement du lieu…", "Loading venue…") }}</p>
        </article>
        <article class="practice-info-card">
          <span class="practice-info-icon" aria-hidden="true">◷</span>
          <div class="section-label">{{ t("Programme hebdomadaire", "Weekly schedule") }}</div>
          <p v-if="rehearsalSchedule" class="practice-info-value">{{ rehearsalSchedule }}</p>
          <p v-else class="empty-state">{{ contentLoaded ? t("Les horaires seront bientôt précisés.", "The schedule will be announced soon.") : t("Chargement des horaires…", "Loading schedule…") }}</p>
        </article>
      </div>
    </section>

    <section class="section social-section">
      <div class="section-heading" v-reveal>
        <div>
          <div class="section-label"><span>04</span> <span>{{ t("Restons en contact", "Stay in touch") }}</span></div>
          <h2>{{ t("Retrouvez-nous", "Find us") }} <em>{{ t("en ligne.", "online.") }}</em></h2>
        </div>
        <span class="section-aside">{{ t("Suivez la vie du chœur sur nos réseaux sociaux", "Follow choir life on our social media") }}</span>
      </div>
      <div v-if="socialLinks.length" class="social-links-grid" v-reveal:stagger>
        <a
          v-for="item in socialLinks"
          :key="item.name"
          class="social-link-card"
          :href="item.url"
          target="_blank"
          rel="noopener noreferrer"
        >
          <span class="social-link-mark" aria-hidden="true">{{ item.mark }}</span>
          <span>{{ item.name }}</span>
          <span class="social-link-arrow" aria-hidden="true">↗</span>
        </a>
      </div>
      <p v-else class="empty-state">{{ t("Nos liens de réseaux sociaux seront bientôt disponibles.", "Our social media links will be available soon.") }}</p>
    </section>

    <section class="section about-photos">
      <div class="section-heading" v-reveal>
        <div><div class="section-label"><span>✳</span> <span>{{ t("La vie de notre chœur", "Life in our choir") }}</span></div>
          <h2>{{ t("Des visages, des voix,", "Faces, voices,") }}<br /><em>{{ t("des souvenirs.", "memories.") }}</em></h2></div>
        <span class="section-aside">{{ t("Quelques instants de vie et de musique", "A few moments from our life and music") }}</span>
      </div>
      <PhotoSlideshow
        v-if="site.choirPhotos?.length"
        :photos="site.choirPhotos"
        :caption="t('Chœur Redemptoris Mater', 'Redemptoris Mater Choir')"
      />
      <p v-else class="choir-photo-empty">
        <span class="empty-notes" aria-hidden="true">♪ ♫ ♪</span>
        {{ t("Les photos du chœur seront bientôt ajoutées.", "Choir photos will be added soon.") }}
      </p>
    </section>
  </div>
</template>
