<template>
  <MolduraConta v-if="token" titulo="Orçamentos" texto="Veja o valor proposto pela oficina e decida com calma.">
    <FiltrosConta caminho="/conta/orcamentos" :atual="filtro" :itens="filtros" />

    <p v-if="ok" class="aviso-ok" role="status"><Check :size="20" aria-hidden="true" />{{ ok }}</p>
    <p v-if="carregando && !orcamentos.length" role="status">Carregando os orçamentos...</p>
    <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />
    <EstadoVazio v-else-if="!orcamentos.length" :titulo="total === 0 ? 'Você ainda não pediu orçamento' : 'Nenhum orçamento nesse filtro'" texto="Escolha uma peça personalizada e conte como você quer.">
      <RouterLink class="botao" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'personalizado' } }">Ver personalizados</RouterLink>
    </EstadoVazio>
    <div v-else class="lista">
      <article v-for="item in orcamentos" :key="item.id" class="cartao">
        <header>
          <div>
            <h2><RouterLink :to="`/produto/${item.produtoId}`">{{ item.titulo }}</RouterLink></h2>
            <p class="discreto">Pedido em {{ quando(item.criadoEm) }}</p>
          </div>
          <span class="selo-status" :data-tom="tomDoStatus(item.status)">{{ item.status }}</span>
        </header>
        <p v-if="item.detalhes">{{ item.detalhes }}</p>
        <p v-if="item.valor == null" class="discreto">A oficina está calculando o valor.</p>
        <p v-else class="valor"><span>Valor proposto</span><strong>{{ moeda(item.valor) }}</strong></p>
        <div v-if="pode(item)" class="acoes">
          <button type="button" class="botao" :disabled="agindo === item.id" @click="agir(item.id, 'aceitar')">Aceitar e criar pedido</button>
          <button type="button" class="botao-texto" :disabled="agindo === item.id" @click="agir(item.id, 'recusar')">Recusar</button>
        </div>
      </article>
    </div>
  </MolduraConta>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { Check } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import EstadoVazio from "./EstadoVazio.vue";
import FiltrosConta from "./FiltrosConta.vue";
import MolduraConta from "./MolduraConta.vue";
import { tomDoStatus } from "./pedidos";
import { lerToken } from "./sessao";
import { moeda } from "../../shared/formato";
import { requisitar } from "../../shared/http";

interface Orcamento {
  id: string;
  produtoId: string;
  titulo: string;
  status: string;
  detalhes: string;
  valor: number | null;
  criadoEm: string;
}

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const erro = ref("");
const ok = ref("");
const agindo = ref("");
const total = ref(0);
const abertos = ref(0);
const aceitos = ref(0);
const recusados = ref(0);
const orcamentos = ref<Orcamento[]>([]);
const filtro = computed(() => {
  const valor = rota.query.filtro;
  return valor === "abertos" || valor === "aceitos" || valor === "recusados" ? valor : "todos";
});
const filtros = computed(() => [
  { id: "todos", nome: "Todos", total: total.value },
  { id: "abertos", nome: "Em aberto", total: abertos.value },
  { id: "aceitos", nome: "Aceitos", total: aceitos.value },
  { id: "recusados", nome: "Recusados", total: recusados.value },
]);

function pode(item: Orcamento) {
  return item.status === "respondido" && item.valor != null;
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
    const resposta = await requisitar(`/api/conta/orcamentos?filtro=${filtro.value}`, {
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (!resposta.ok) throw new Error("orcamentos");
    const corpo = (await resposta.json()) as {
      total?: number;
      abertos?: number;
      aceitos?: number;
      recusados?: number;
      orcamentos?: Orcamento[];
    };
    total.value = corpo.total ?? 0;
    abertos.value = corpo.abertos ?? 0;
    aceitos.value = corpo.aceitos ?? 0;
    recusados.value = corpo.recusados ?? 0;
    orcamentos.value = corpo.orcamentos ?? [];
  } catch {
    erro.value = "Não foi possível carregar os orçamentos.";
  } finally {
    carregando.value = false;
  }
}

async function agir(id: string, acao: "aceitar" | "recusar") {
  ok.value = "";
  erro.value = "";
  agindo.value = id;
  try {
    const resposta = await requisitar(`/api/conta/orcamentos/${id}/${acao}`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) {
      const corpo = (await resposta.json().catch(() => null)) as { erros?: string[] } | null;
      erro.value = corpo?.erros?.find((item) => item.trim()) || "Não foi possível atualizar o orçamento.";
      return;
    }
    if (acao === "aceitar") {
      await router.push({ path: "/conta/pedidos", query: { aviso: "aceito" } });
      return;
    }
    ok.value = "Orçamento recusado.";
    await carregar();
  } catch {
    erro.value = "Não foi possível atualizar o orçamento.";
  } finally {
    agindo.value = "";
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
  ok.value = "";
  void carregar();
});
</script>

<style scoped>
.aviso-ok {
  margin-bottom: 1.25rem;
}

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

h2 a {
  color: var(--tinta) !important;
}

.valor {
  display: flex;
  gap: 1rem;
  align-items: baseline;
  justify-content: space-between;
  padding-top: 0.9rem;
  border-top: 1px solid var(--linha);
}

.valor strong {
  font-family: var(--fonte-titulo);
  font-size: 1.5rem;
}

.acoes {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}
</style>
