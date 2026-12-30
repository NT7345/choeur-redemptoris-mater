<script setup>
import { computed } from "vue";
import { useRoute } from "vue-router";
import { t } from "../composables/i18n.js";
import { site, contentLoaded, newsImages } from "../composables/content.js";
import { formatDate, safeImageUrl } from "../composables/format.js";
import PhotoSlideshow from "../components/PhotoSlideshow.vue";

const route = useRoute();
const item = computed(() => site.news.find(news => news.id === route.params.id));
const photos = computed(() => (item.value ? newsImages(item.value).filter(safeImageUrl).map(imageUrl => ({ imageUrl })) : []));
</script>

<template>
  <div class="page">
    <section class="section news-detail-page">
      <RouterLink class="underlined-link news-back" to="/actualites">{{ t("← Toutes les actualités", "← All news") }}</RouterLink>
      <article v-if="item" class="news-detail-article">
        <img
          v-if="photos.length"
          class="news-detail-featured-image"
          :src="photos[0].imageUrl"
          :alt="`${item.title} · ${t('photo principale', 'main photo')}`"
        />
        <div class="news-detail-copy" v-reveal>
          <div class="section-label"><span>{{ t("Le journal du chœur", "The choir journal") }}</span></div>
          <h1>{{ item.title }}</h1>
          <p class="news-detail-date">{{ t("Publié le", "Published on") }} {{ formatDate(item.publishedAt) }}</p>
          <div class="news-detail-body">{{ item.body }}</div>
        </div>
        <PhotoSlideshow v-if="photos.length > 1" :photos="photos" :caption="item.title" />
      </article>
      <p v-else-if="contentLoaded" class="empty-state">{{ t("Cette actualité est introuvable.", "This article could not be found.") }}</p>
      <p v-else class="empty-state shimmer">{{ t("Chargement de l’actualité…", "Loading article…") }}</p>
    </section>
  </div>
</template>
