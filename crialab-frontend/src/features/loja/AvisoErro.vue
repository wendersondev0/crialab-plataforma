<template>
  <div class="aviso-erro" role="alert">
    <CircleAlert :size="20" aria-hidden="true" />
    <span>{{ texto }}</span>
    <button class="botao-linha" type="button" @click="$emit('tentar')">Tentar de novo</button>
  </div>
</template>

<script setup lang="ts">
import { CircleAlert } from "@lucide/vue";

defineProps<{ texto: string }>();
defineEmits<{ tentar: [] }>();
</script>

<style scoped>
.aviso-erro span {
  flex: 1 1 12rem;
}
</style>
