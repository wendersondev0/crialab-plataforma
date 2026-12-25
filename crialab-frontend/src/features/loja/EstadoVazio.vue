<template>
  <div class="vazio">
    <img src="/loja/mascote.webp" alt="" width="150" height="127" />
    <h2>{{ titulo }}</h2>
    <p v-if="texto" class="discreto">{{ texto }}</p>
    <div class="acoes"><slot /></div>
  </div>
</template>

<script setup lang="ts">
defineProps<{ titulo: string; texto?: string }>();
</script>

<style scoped>
.vazio {
  display: grid;
  gap: 0.6rem;
  justify-items: center;
  padding: 3rem 1rem;
  border-radius: var(--raio);
  background: var(--fundo-suave);
  text-align: center;
}

.vazio p {
  max-width: 42ch;
}

.acoes {
  display: flex;
  flex-wrap: wrap;
  gap: 0.6rem;
  justify-content: center;
  margin-top: 0.6rem;
}
</style>
