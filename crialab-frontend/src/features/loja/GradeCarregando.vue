<template>
  <div role="status">
    <span class="so-leitor">{{ texto }}</span>
    <div class="grade-pecas" aria-hidden="true">
      <div v-for="n in quantidade" :key="n" class="molde">
        <span class="foto"></span>
        <span class="linha"></span>
        <span class="linha curta"></span>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
withDefaults(defineProps<{ texto?: string; quantidade?: number }>(), { texto: "Carregando as peças...", quantidade: 8 });
</script>

<style scoped>
.molde {
  display: grid;
  gap: 0.6rem;
}

.foto,
.linha {
  border-radius: 8px;
  background: linear-gradient(100deg, #eef1f3 40%, #f8f9fa 50%, #eef1f3 60%) 0 0 / 200% 100%;
  animation: brilho 1.4s linear infinite;
}

.foto {
  aspect-ratio: 1;
  border-radius: var(--raio);
}

.linha {
  height: 1rem;
}

.curta {
  width: 55%;
}

@keyframes brilho {
  from {
    background-position: 150% 0;
  }

  to {
    background-position: -50% 0;
  }
}
</style>
