<script setup>
// Bandeau de mots qui défile en continu.
defineProps({ words: { type: Array, required: true } });
</script>

<template>
  <div class="word-marquee" aria-hidden="true">
    <div class="word-marquee-track">
      <template v-for="copy in 2" :key="copy">
        <span v-for="word in words" :key="`${copy}-${word}`">{{ word }}<i>✳</i></span>
      </template>
    </div>
  </div>
</template>
