<template>
  <a v-if="preenchido(url)" :href="url" target="_blank" rel="noopener" :aria-label="nome">
    <img v-if="preenchido(logo)" :src="caminhoMidia(logo)" :alt="nome" />
    <span v-else>{{ nome }}</span>
  </a>
  <img v-else-if="preenchido(logo)" :src="caminhoMidia(logo)" :alt="nome" />
  <span v-else>{{ nome }}</span>
</template>

<script setup lang="ts">
import { caminhoMidia } from "./home";
import { preenchido } from "./institucional";

defineProps<{
  nome: string;
  logo: string;
  url: string;
}>();
</script>
