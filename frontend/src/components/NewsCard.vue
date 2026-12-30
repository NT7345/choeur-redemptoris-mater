<script setup>
import { computed } from "vue";
import { t } from "../composables/i18n.js";
import { newsImages } from "../composables/content.js";
import { formatDate, safeImageUrl } from "../composables/format.js";

const props = defineProps({
  item: { type: Object, required: true },
  index: { type: Number, default: 0 }
});
const image = computed(() => newsImages(props.item)[0]);
</script>

<template>
  <RouterLink class="news-card" :to="`/actualites/${encodeURIComponent(item.id)}`" :aria-label="`${t('Lire l’actualité', 'Read news article')}: ${item.title}`">
    <span v-if="safeImageUrl(image)" class="news-image-frame">
      <img class="news-image" :src="image" :alt="item.title" :loading="index > 2 ? 'lazy' : 'eager'" />
    </span>
    <span class="news-date">{{ t("Publié le", "Published on") }} {{ formatDate(item.publishedAt) }}</span>
    <h3>{{ item.title }}</h3>
    <p>{{ item.body }}</p>
    <span class="news-arrow">{{ t("Lire l’article", "Read article") }} <i aria-hidden="true">{{ index === 0 ? "✳" : "↗" }}</i></span>
  </RouterLink>
</template>
