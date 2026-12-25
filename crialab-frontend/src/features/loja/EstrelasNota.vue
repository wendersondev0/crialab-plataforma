<template>
  <span class="estrelas" role="img" :aria-label="`Nota ${numero(nota)} de ${MAXIMO}`">
    <Star v-for="n in MAXIMO" :key="n" :size="17" :class="{ cheia: n <= Math.round(nota) }" aria-hidden="true" />
  </span>
</template>

<script setup lang="ts">
import { Star } from "@lucide/vue";
import { numero } from "../../shared/formato";

const MAXIMO = 5;
defineProps<{ nota: number }>();
</script>

<style scoped>
.estrelas {
  display: inline-flex;
  gap: 1px;
  color: #a9b3bd;
}

.cheia {
  color: #d9690f;
  fill: currentColor;
}
</style>
