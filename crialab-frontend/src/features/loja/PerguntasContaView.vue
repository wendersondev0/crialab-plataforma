<template>
  <MolduraConta v-if="token" titulo="Perguntas" texto="O que você perguntou nas peças e o que a oficina respondeu.">
    <FiltrosConta caminho="/conta/perguntas" :atual="filtro" :itens="filtros" />

    <p v-if="carregando && !perguntas.length" role="status">Carregando as perguntas...</p>
    <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />
    <EstadoVazio v-else-if="!perguntas.length" :titulo="total === 0 ? 'Você ainda não fez perguntas' : 'Nenhuma pergunta nesse filtro'" texto="Ficou em dúvida sobre uma peça? Pergunte na página dela.">
      <RouterLink class="botao" to="/produtos">Ver as peças</RouterLink>
    </EstadoVazio>
    <div v-else class="lista">
      <article v-for="item in perguntas" :key="item.id" class="cartao">
        <header>
          <div>
            <h2>{{ item.texto }}</h2>
            <p class="discreto">Enviada em {{ quando(item.criadoEm) }}</p>
          </div>
          <span class="selo-status" :data-tom="respondida(item.resposta) ? 'bom' : 'espera'">{{ respondida(item.resposta) ? "Respondida" : "Aguardando" }}</span>
        </header>
        <p v-if="respondida(item.resposta)" class="resposta"><strong>Cria Lab:</strong> {{ item.resposta }}</p>
        <p v-else class="discreto">A oficina ainda não respondeu.</p>
        <RouterLink :to="`/produto/${item.produtoId}`">Ver a peça</RouterLink>
      </article>
    </div>
  </MolduraConta>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import AvisoErro from "./AvisoErro.vue";
import EstadoVazio from "./EstadoVazio.vue";
import FiltrosConta from "./FiltrosConta.vue";
import MolduraConta from "./MolduraConta.vue";
import { lerToken } from "./sessao";
import { requisitar } from "../../shared/http";

interface Pergunta {
  id: string;
  produtoId: string;
  texto: string;
  resposta: string;
  criadoEm: string;
}

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const erro = ref("");
const total = ref(0);
const aguardando = ref(0);
const respondidas = ref(0);
const perguntas = ref<Pergunta[]>([]);
const filtro = computed(() => {
  const valor = rota.query.filtro;
  return valor === "aguardando" || valor === "respondidas" ? valor : "todas";
});
const filtros = computed(() => [
  { id: "todas", nome: "Todas", total: total.value },
  { id: "aguardando", nome: "Aguardando", total: aguardando.value },
  { id: "respondidas", nome: "Respondidas", total: respondidas.value },
]);

function respondida(resposta: string) {
  return resposta.trim().length > 0;
}

function quando(iso: string) {
  const data = new Date(iso);
  const parte = (numero: number) => String(numero).padStart(2, "0");
  return `${parte(data.getDate())}/${parte(data.getMonth() + 1)}/${data.getFullYear()}`;
}

async function carregar() {
  erro.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar(`/api/conta/perguntas?filtro=${filtro.value}`, {
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (!resposta.ok) throw new Error("perguntas");
    const corpo = (await resposta.json()) as {
      total?: number;
      aguardando?: number;
      respondidas?: number;
      perguntas?: Pergunta[];
    };
    total.value = corpo.total ?? 0;
    aguardando.value = corpo.aguardando ?? 0;
    respondidas.value = corpo.respondidas ?? 0;
    perguntas.value = corpo.perguntas ?? [];
  } catch {
    erro.value = "Não foi possível carregar as perguntas.";
  } finally {
    carregando.value = false;
  }
}

onMounted(() => {
  if (!token.value) {
    void router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
    return;
  }
  void carregar();
});

watch(filtro, () => {
  void carregar();
});
</script>

<style scoped>
.lista,
.cartao {
  display: grid;
  gap: 1rem;
}

header {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem 1rem;
  align-items: start;
  justify-content: space-between;
}

h2 {
  font-size: 1.2rem !important;
}

.resposta {
  padding: 0.8rem 1rem;
  border-radius: var(--raio-campo);
  background: var(--fundo-suave);
}

.cartao > a {
  width: fit-content;
  font-weight: 600;
}
</style>
