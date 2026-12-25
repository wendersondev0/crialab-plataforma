<template>
  <div class="miolo">
    <EstadoVazio :titulo="falhaDoSistema ? 'Algo deu errado do nosso lado' : 'Essa página não existe'" :texto="falhaDoSistema ? 'Tente de novo em instantes. Se continuar, fale com a gente.' : 'O endereço pode ter mudado ou a peça saiu da vitrine.'">
      <RouterLink class="botao" to="/produtos">Ver as peças</RouterLink>
      <RouterLink class="botao-linha" to="/">Ir para o início</RouterLink>
      <RouterLink class="botao-texto" to="/contato">Falar com a oficina</RouterLink>
    </EstadoVazio>
    <p v-if="falhaDoSistema && id" class="codigo discreto">Código para o atendimento: {{ id }}</p>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import EstadoVazio from "./EstadoVazio.vue";
import { requisitar } from "../../shared/http";

const falhaDoSistema = useRoute().name === "erro";
const id = ref("");

async function carregar() {
  const resposta = await requisitar("/api/loja/erro").catch(() => null);
  if (!resposta?.ok) return;
  const corpo = (await resposta.json()) as { id?: string | null };
  id.value = corpo.id ?? "";
}

if (falhaDoSistema) void carregar();
</script>

<style scoped>
.codigo {
  margin-top: 1rem;
  font-size: 0.9rem;
  text-align: center;
  overflow-wrap: anywhere;
}
</style>
