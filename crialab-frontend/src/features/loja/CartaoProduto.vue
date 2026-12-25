<template>
  <RouterLink class="peca" :to="`/produto/${peca.id}`">
    <span class="foto">
      <img :src="caminhoMidia(peca.foto)" :alt="peca.titulo" loading="lazy" decoding="async" />
      <span class="modalidade" :data-tipo="peca.modalidadeId">{{ peca.modalidadeNome }}</span>
    </span>
    <span class="titulo">{{ peca.titulo }}</span>
    <span class="preco">{{ moeda(peca.preco) }}</span>
    <span v-if="personalizado" class="nota">Preço médio, fechado no orçamento</span>
    <span class="nota">{{ textoPrazo(peca) }}</span>
  </RouterLink>
</template>

<script setup lang="ts">
import { computed } from "vue";
import { RouterLink } from "vue-router";
import { caminhoMidia, moeda, textoPrazo, type PecaCartao } from "./home";

const props = defineProps<{ peca: PecaCartao }>();
const personalizado = computed(() => props.peca.modalidadeId === "personalizado");
</script>

<style scoped>
.peca {
  display: grid;
  gap: 0.2rem;
  align-content: start;
  border-radius: var(--raio);
  color: var(--tinta);
  text-decoration: none;
}

.foto {
  position: relative;
  display: block;
  margin-bottom: 0.55rem;
  overflow: hidden;
  border-radius: var(--raio);
  background: var(--fundo-suave);
}

.foto img {
  display: block;
  width: 100%;
  aspect-ratio: 1;
  object-fit: cover;
  transition: transform 0.5s var(--saida);
}

.peca:hover .foto img {
  transform: scale(1.045);
}

.modalidade {
  position: absolute;
  bottom: 0.6rem;
  left: 0.6rem;
  padding: 0.2rem 0.6rem;
  border-radius: 6px;
  background: #fff;
  color: var(--tinta);
  font-size: 0.8125rem;
  font-weight: 650;
}

.modalidade[data-tipo="pronta-entrega"] {
  background: var(--verde);
  color: #fff;
}

.titulo {
  font-weight: 550;
  line-height: 1.35;
  overflow-wrap: anywhere;
}

.peca:hover .titulo {
  text-decoration: underline;
  text-underline-offset: 3px;
}

.preco {
  font-family: var(--fonte-titulo);
  font-size: 1.3rem;
  font-weight: 700;
}

.nota {
  color: var(--tinta-suave);
  font-size: 0.875rem;
  line-height: 1.4;
}
</style>
