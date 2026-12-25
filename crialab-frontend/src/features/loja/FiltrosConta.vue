<template>
  <nav class="filtros" aria-label="Filtros">
    <RouterLink v-for="item in itens" :key="item.id" :to="{ path: caminho, query: { filtro: item.id } }" custom v-slot="{ href, navigate }">
      <a :href="href" :aria-current="atual === item.id ? 'page' : undefined" @click="navigate">{{ item.nome }} <span>{{ item.total }}</span></a>
    </RouterLink>
  </nav>
</template>

<script setup lang="ts">
import { RouterLink } from "vue-router";

defineProps<{ caminho: string; atual: string; itens: { id: string; nome: string; total: number }[] }>();
</script>

<style scoped>
.filtros {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  margin-bottom: 1.5rem;
}

.filtros a {
  display: inline-flex;
  gap: 0.5rem;
  align-items: center;
  min-height: 44px;
  padding: 0 0.95rem;
  border: 1px solid var(--linha);
  border-radius: 999px;
  color: var(--tinta);
  font-weight: 550;
  text-decoration: none;
}

.filtros a:hover {
  border-color: var(--tinta);
}

.filtros a[aria-current="page"] {
  border-color: var(--tinta);
  background: var(--tinta);
  color: #fff;
}

.filtros span {
  font-variant-numeric: tabular-nums;
  opacity: 0.75;
}
</style>
