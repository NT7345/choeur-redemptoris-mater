<script setup>
import { t } from "../composables/i18n.js";
import { site, contentLoaded, contentError } from "../composables/content.js";
import NewsCard from "../components/NewsCard.vue";
</script>

<template>
  <div class="page">
    <section class="section news-section">
      <div class="section-heading" v-reveal>
        <div><div class="section-label"><span>02</span> <span>{{ t("Le journal du chœur", "The choir journal") }}</span></div>
          <h2>{{ t("Les dernières", "Latest") }} <em>{{ t("nouvelles", "news") }}</em></h2></div>
        <span class="section-aside">{{ t("La vie du chœur, au fil des jours", "The life of our choir, day by day") }}</span>
      </div>
      <div v-if="!contentLoaded" class="loading-card shimmer">{{ t("Chargement des actualités…", "Loading news…") }}</div>
      <p v-else-if="contentError" class="empty-state">{{ t("Les actualités n’ont pas pu être chargées.", "News could not be loaded.") }} {{ contentError }}</p>
      <p v-else-if="!site.news.length" class="empty-state">{{ t("Les prochaines nouvelles du chœur apparaîtront ici.", "The choir's latest news will appear here.") }}</p>
      <div v-else class="news-grid" v-reveal:stagger>
        <NewsCard v-for="(item, index) in site.news" :key="item.id" :item="item" :index="index" />
      </div>
    </section>
  </div>
</template>
