<template>
  <div class="miolo porta">
    <img src="/loja/mascote.webp" alt="" width="640" height="540" />
    <section>
      <h1>{{ titulo }}</h1>
      <p class="discreto">{{ texto }}</p>
      <slot />
    </section>
  </div>
</template>

<script setup lang="ts">
defineProps<{ titulo: string; texto: string }>();
</script>

<style scoped>
.porta {
  display: grid;
  max-width: 960px;
}

.porta > img {
  display: none;
}

section {
  display: grid;
  gap: 1.25rem;
  width: min(420px, 100%);
  margin: 0 auto;
}

section > p:first-of-type {
  margin-top: -0.75rem;
}

@media (min-width: 860px) {
  .porta {
    grid-template-columns: 1fr 1fr;
    gap: 4rem;
    align-items: center;
  }

  .porta > img {
    display: block;
    box-sizing: border-box;
    width: 100%;
    height: 100%;
    max-height: 560px;
    padding: 2.5rem;
    border-radius: 24px;
    background: var(--laranja);
    object-fit: contain;
  }
}
</style>
