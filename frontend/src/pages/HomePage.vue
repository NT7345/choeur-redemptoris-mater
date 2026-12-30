<script setup>
import { computed } from "vue";
import { t } from "../composables/i18n.js";
import { site, nextEvent, contentLoaded, whatsappUrl } from "../composables/content.js";
import { formatDate, formatTime, safeImageUrl } from "../composables/format.js";
import HeroArt from "../components/HeroArt.vue";
import WordMarquee from "../components/WordMarquee.vue";
import PhotoSlideshow from "../components/PhotoSlideshow.vue";
import NewsCard from "../components/NewsCard.vue";
import EventStatus from "../components/EventStatus.vue";
import AnimatedNumber from "../components/AnimatedNumber.vue";

const FOUNDED = 2010;
const years = new Date().getFullYear() - FOUNDED;
const choirPhotos = computed(() => (site.choirPhotos || []).slice(0, 4));

const marqueeWords = computed(() => t(
  ["Louange", "Harmonie", "Foi", "Partage", "Joie", "Prière", "Famille", "Espérance"],
  ["Praise", "Harmony", "Faith", "Fellowship", "Joy", "Prayer", "Family", "Hope"]
));

const pillars = computed(() => [
  { icon: "♪", title: t("Chanter", "Sing"), text: t("Former les voix avec patience, du plus petit au plus grand, pour que chacun trouve sa place dans l’harmonie.", "Training voices with patience, from the youngest to the oldest, so everyone finds their place in the harmony.") },
  { icon: "✝", title: t("Prier", "Pray"), text: t("Faire de chaque chant une prière et accompagner la liturgie avec ferveur et beauté.", "Making every song a prayer and supporting the liturgy with fervour and beauty.") },
  { icon: "✳", title: t("Grandir", "Grow"), text: t("Apprendre la discipline, l’écoute et la confiance en soi, au chœur comme dans la vie.", "Learning discipline, listening and self-confidence, in the choir as in life.") },
  { icon: "♥", title: t("Partager", "Share"), text: t("Offrir notre musique à la paroisse, aux familles et à toute la ville de Goma.", "Offering our music to the parish, to families and to the whole city of Goma.") }
]);

const latestNews = computed(() => site.news.slice(0, 3));
</script>

<template>
  <div class="page page-home">
    <section class="hero">
      <div class="hero-text">
        <span class="eyebrow hero-rise" style="--d: 0"><span class="eyebrow-dot"></span>{{ t("Une voix, un cœur, une famille", "One voice, one heart, one family") }}</span>
        <h1 class="hero-title">
          <span class="hero-line"><span class="hero-rise" style="--d: 1">{{ t("Chanter ensemble,", "Singing together,") }}</span></span>
          <span class="hero-line"><em class="hero-rise" style="--d: 2">{{ t("grandir en harmonie.", "growing in harmony.") }}</em></span>
        </h1>
        <p class="hero-rise" style="--d: 3">{{ t("Bienvenue dans l’univers du Chœur des petits chanteurs Redemptoris Mater. Découvrez nos actualités, nos concerts, et partagez avec nous la joie de la musique.", "Welcome to the Redemptoris Mater Children's Choir. Discover our news and concerts, and share the joy of music with us.") }}</p>
        <div class="hero-actions hero-rise" style="--d: 4">
          <RouterLink class="button button-gold button-shine" to="/evenements">{{ t("Découvrir les concerts", "Discover our concerts") }} <span aria-hidden="true">→</span></RouterLink>
          <RouterLink class="text-link" to="/actualites">{{ t("Notre actualité", "Our news") }} <span aria-hidden="true">↓</span></RouterLink>
        </div>
        <div class="hero-note hero-rise" style="--d: 5"><span class="note-icon">♫</span><span>{{ t("Des voix qui rassemblent,", "Voices that bring us together,") }}<br /><strong>{{ t("des souvenirs qui restent.", "memories that stay with us.") }}</strong></span></div>
      </div>
      <HeroArt />
      <div class="hero-footer">
        <span>{{ t("Goma, République Démocratique du Congo", "Goma, Democratic Republic of the Congo") }}</span>
        <span>{{ t("Écouter · Partager · S’émerveiller", "Listen · Share · Be inspired") }}</span>
        <span class="scroll-cue">{{ t("Faites défiler", "Scroll down") }} <i aria-hidden="true">↓</i></span>
      </div>
    </section>

    <WordMarquee :words="marqueeWords" />

    <section class="section choir-photo-section">
      <div class="section-heading" v-reveal>
        <div><div class="section-label"><span>✳</span> <span>{{ t("Le chœur en images", "The choir in pictures") }}</span></div>
          <h2>{{ t("Bienvenue dans notre", "Welcome to our") }} <em>{{ t("univers.", "world.") }}</em></h2></div>
        <RouterLink class="section-aside section-aside-link" to="/a-propos">{{ t("Découvrir le chœur", "Meet the choir") }} →</RouterLink>
      </div>
      <PhotoSlideshow
        v-if="choirPhotos.length"
        :photos="choirPhotos"
        :caption="t('Chœur Redemptoris Mater', 'Redemptoris Mater Choir')"
      />
      <p v-else class="choir-photo-empty">{{ t("Les photos du chœur seront bientôt ajoutées.", "Choir photos will be added soon.") }}</p>
    </section>

    <section class="section pillars-section">
      <div class="section-heading" v-reveal>
        <div><div class="section-label"><span>01</span> <span>{{ t("Ce qui nous anime", "What drives us") }}</span></div>
          <h2>{{ t("Quatre mots,", "Four words,") }} <em>{{ t("une seule mission.", "one mission.") }}</em></h2></div>
      </div>
      <div class="pillars-grid" v-reveal:stagger>
        <article v-for="(pillar, index) in pillars" :key="pillar.title" class="pillar-card">
          <span class="pillar-number">0{{ index + 1 }}</span>
          <span class="pillar-icon" aria-hidden="true">{{ pillar.icon }}</span>
          <h3>{{ pillar.title }}</h3>
          <p>{{ pillar.text }}</p>
        </article>
      </div>
    </section>

    <section class="figures-band">
      <div class="figures-grid" v-reveal:stagger>
        <div class="figure"><strong><AnimatedNumber :value="FOUNDED" :from="1980" /></strong><span>{{ t("l’année où tout a commencé", "the year it all began") }}</span></div>
        <div class="figure"><strong><AnimatedNumber :value="years" /></strong><span>{{ t("années de chant et de prière", "years of song and prayer") }}</span></div>
        <div class="figure"><strong><AnimatedNumber :value="200" />+</strong><span>{{ t("chantres, petits et grands", "singers, young and old") }}</span></div>
        <div class="figure"><strong>1</strong><span>{{ t("paroisse : Bienheureuse Anuarite", "parish: Blessed Anuarite") }}</span></div>
      </div>
    </section>

    <section v-if="nextEvent" class="next-concert">
      <div class="next-concert-inner" v-reveal="'zoom'">
        <div class="next-concert-copy">
          <div class="section-label section-label-light"><span>02</span> <span>{{ t("Prochain rendez-vous", "Next performance") }}</span></div>
          <h2>{{ nextEvent.title }}</h2>
          <p class="next-concert-meta">{{ formatDate(nextEvent.date) }} · {{ formatTime(nextEvent.date) }} · {{ nextEvent.venue }}</p>
          <EventStatus :date="nextEvent.date" variant="tiles" />
          <RouterLink class="button button-gold button-shine" :to="`/evenements/${encodeURIComponent(nextEvent.id)}`">{{ t("Réserver mes places", "Book my seats") }} <span aria-hidden="true">→</span></RouterLink>
        </div>
        <div class="next-concert-poster">
          <img v-if="safeImageUrl(nextEvent.imageUrl)" :src="nextEvent.imageUrl" :alt="`${t('Affiche', 'Poster')}: ${nextEvent.title}`" />
        </div>
      </div>
    </section>

    <section class="section news-section">
      <div class="section-heading" v-reveal>
        <div><div class="section-label"><span>03</span> <span>{{ t("Le journal du chœur", "The choir journal") }}</span></div>
          <h2>{{ t("Les dernières", "Latest") }} <em>{{ t("nouvelles", "news") }}</em></h2></div>
        <RouterLink class="section-aside section-aside-link" to="/actualites">{{ t("Toutes les actualités", "All news") }} →</RouterLink>
      </div>
      <div v-if="latestNews.length" class="news-grid" v-reveal:stagger>
        <NewsCard v-for="(item, index) in latestNews" :key="item.id" :item="item" :index="index" />
      </div>
      <p v-else-if="contentLoaded" class="empty-state">{{ t("Les prochaines nouvelles du chœur apparaîtront ici.", "The choir's latest news will appear here.") }}</p>
      <div v-else class="loading-card shimmer">{{ t("Chargement des actualités…", "Loading news…") }}</div>
    </section>

    <section class="quote-section">
      <blockquote v-reveal>
        <span class="quote-mark" aria-hidden="true">“</span>
        <p>{{ t("Celui qui chante bien prie deux fois.", "Whoever sings well prays twice.") }}</p>
        <footer>— {{ t("attribué à saint Augustin", "attributed to Saint Augustine") }}</footer>
      </blockquote>
    </section>

    <section class="join-section">
      <span class="join-spark">✳</span>
      <span v-for="n in 6" :key="n" class="join-note" :style="{ '--n': n }" aria-hidden="true">{{ n % 2 ? "♪" : "♫" }}</span>
      <div class="section-label section-label-light" v-reveal><span>{{ t("Et la suite ?", "What comes next?") }}</span></div>
      <h2 v-reveal>{{ t("Un prochain concert,", "A new concert,") }}<br /><em>{{ t("une nouvelle histoire.", "a new story.") }}</em></h2>
      <div class="join-actions" v-reveal>
        <RouterLink class="button button-gold button-shine" to="/evenements">{{ t("Nous rejoindre en concert", "Join us at a concert") }} <span>↗</span></RouterLink>
        <a class="button button-ghost" :href="whatsappUrl" target="_blank" rel="noopener noreferrer">{{ t("Envie de chanter avec nous ?", "Want to sing with us?") }} <span>↗</span></a>
      </div>
    </section>
  </div>
</template>
