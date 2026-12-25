<template>
  <MolduraConta v-if="token" titulo="Meus pedidos" texto="Acompanhe a produção e a entrega das suas peças.">
    <FiltrosConta caminho="/conta/pedidos" :atual="filtro" :itens="filtros" />

    <p v-if="ok" class="aviso-ok" role="status"><Check :size="20" aria-hidden="true" />{{ ok }}</p>
    <p v-if="carregando && !pedidos.length" role="status">Carregando os pedidos...</p>
    <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />
    <EstadoVazio v-else-if="!pedidos.length" :titulo="total === 0 ? 'Você ainda não fez pedidos' : 'Nenhum pedido nesse filtro'">
      <RouterLink class="botao" to="/produtos">Ver as peças</RouterLink>
    </EstadoVazio>
    <div v-else class="lista">
      <article v-for="pedido in pedidos" :key="pedido.id" class="cartao">
        <header>
          <div>
            <h2>Pedido de {{ quando(pedido.criadoEm) }}</h2>
            <p class="discreto">{{ pedido.id }}</p>
          </div>
          <span class="selo-status" :data-tom="tomDoStatus(pedido.status)">{{ pedido.status }}</span>
        </header>

        <ol v-if="posicaoDoPedido(pedido.status) !== null" class="andamento" :aria-label="`Situação: ${pedido.status}`">
          <li v-for="(etapa, indice) in ETAPAS_DO_PEDIDO" :key="etapa" :class="{ feita: indice <= (posicaoDoPedido(pedido.status) ?? 0) }">{{ etapa }}</li>
        </ol>

        <ul>
          <li v-if="!pedido.itens.length">Sem itens</li>
          <li v-for="item in pedido.itens" :key="item.id">
            <span>{{ item.quantidade }}x {{ item.titulo }}</span>
            <span>{{ moeda(item.totalLinha) }}</span>
          </li>
          <li v-if="pedido.freteCobrado > 0 || pedido.freteNome" class="discreto"><span>{{ pedido.freteNome || "Frete" }}</span><span>{{ pedido.freteCobrado === 0 ? "Grátis" : moeda(pedido.freteCobrado) }}</span></li>
          <li class="total"><span>Total{{ pedido.forma ? ` (${formaPagamento(pedido.forma)})` : "" }}</span><strong>{{ moeda(pedido.total) }}</strong></li>
        </ul>
        <p v-if="pedido.endereco" class="discreto">Entrega em {{ pedido.endereco }}{{ pedido.cep ? `, CEP ${pedido.cep}` : "" }}</p>
        <p v-if="!simulaPagamento && aberto(pedido.status)" class="combinar">Vamos combinar o pagamento com você pelo contato da loja.</p>
        <div class="acoes">
          <button v-if="simulaPagamento && aberto(pedido.status)" type="button" class="botao" :disabled="agindo === pedido.id" @click="agir(pedido.id, 'pagar')">Simular pagamento</button>
          <RouterLink v-if="recibo(pedido.status)" class="botao-linha" :to="`/recibo/${pedido.id}`">Ver recibo</RouterLink>
          <button v-if="pedido.status === 'entregue'" type="button" class="botao-texto" :disabled="agindo === pedido.id" @click="agir(pedido.id, 'devolver')">Pedir devolução</button>
          <template v-if="aberto(pedido.status)">
            <button v-if="confirmando !== pedido.id" type="button" class="botao-texto" @click="confirmando = pedido.id">Cancelar pedido</button>
            <span v-else class="confirmar">
              Cancelar mesmo?
              <button type="button" class="botao-linha" :disabled="agindo === pedido.id" @click="agir(pedido.id, 'cancelar')">Sim, cancelar</button>
              <button type="button" class="botao-texto" @click="confirmando = ''">Não</button>
            </span>
          </template>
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
import { ETAPAS_DO_PEDIDO, formaPagamento, posicaoDoPedido, tomDoStatus } from "./pedidos";
import { lerToken } from "./sessao";
import { dataCurta, moeda, paraCampoDataHora } from "../../shared/formato";
import { requisitar } from "../../shared/http";

interface ItemPedido {
  id: string;
  titulo: string;
  quantidade: number;
  totalLinha: number;
}

interface Pedido {
  id: string;
  status: string;
  criadoEm: string;
  forma: string;
  endereco: string;
  cep: string;
  freteNome: string;
  freteCobrado: number;
  total: number;
  itens: ItemPedido[];
}

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const erro = ref("");
const ok = ref("");
const agindo = ref("");
const confirmando = ref("");
const simulaPagamento = ref(false);
const total = ref(0);
const abertos = ref(0);
const andamento = ref(0);
const entregues = ref(0);
const encerrados = ref(0);
const pedidos = ref<Pedido[]>([]);
const filtro = computed(() => {
  const valor = rota.query.filtro;
  return valor === "abertos" || valor === "andamento" || valor === "entregues" || valor === "encerrados" ? valor : "todos";
});
const filtros = computed(() => [
  { id: "todos", nome: "Todos", total: total.value },
  { id: "abertos", nome: "Aguardando", total: abertos.value },
  { id: "andamento", nome: "Em andamento", total: andamento.value },
  { id: "entregues", nome: "Entregues", total: entregues.value },
  { id: "encerrados", nome: "Encerrados", total: encerrados.value },
]);

function aberto(status: string) {
  return status === "aguardando pagamento" || status === "novo";
}

function recibo(status: string) {
  return status !== "aguardando pagamento" && status !== "novo" && status !== "cancelado";
}

function quando(iso: string) {
  return dataCurta(paraCampoDataHora(new Date(iso)));
}

async function carregar() {
  erro.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar(`/api/conta/pedidos?filtro=${filtro.value}`, {
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (!resposta.ok) throw new Error("pedidos");
    const corpo = (await resposta.json()) as {
      total?: number;
      abertos?: number;
      andamento?: number;
      entregues?: number;
      encerrados?: number;
      pedidos?: Pedido[];
    };
    total.value = corpo.total ?? 0;
    abertos.value = corpo.abertos ?? 0;
    andamento.value = corpo.andamento ?? 0;
    entregues.value = corpo.entregues ?? 0;
    encerrados.value = corpo.encerrados ?? 0;
    pedidos.value = corpo.pedidos ?? [];
  } catch {
    erro.value = "Não foi possível carregar os pedidos.";
  } finally {
    carregando.value = false;
  }
}

async function carregarOpcoes() {
  const resposta = await requisitar("/api/conta/pedidos/opcoes", { headers: { Authorization: `Bearer ${lerToken()}` } }).catch(() => null);
  if (!resposta?.ok) return;
  const corpo = (await resposta.json()) as { simularPagamento?: boolean };
  simulaPagamento.value = corpo.simularPagamento === true;
}

async function agir(id: string, acao: "pagar" | "cancelar" | "devolver") {
  ok.value = "";
  erro.value = "";
  agindo.value = id;
  try {
    const resposta = await requisitar(`/api/conta/pedidos/${id}/${acao}`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) {
      const corpo = (await resposta.json().catch(() => null)) as { erros?: string[] } | null;
      erro.value = corpo?.erros?.find((item) => item.trim()) || "Não foi possível atualizar o pedido.";
      return;
    }
    ok.value = acao === "pagar"
      ? "Pagamento simulado. Pedido marcado como pago."
      : acao === "cancelar"
        ? "Pedido cancelado."
        : "Pedido de devolução registrado.";
    await carregar();
  } catch {
    erro.value = "Não foi possível atualizar o pedido.";
  } finally {
    agindo.value = "";
    confirmando.value = "";
  }
}

onMounted(() => {
  if (!token.value) {
    void router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
    return;
  }
  if (rota.query.aviso === "aceito") ok.value = "Orçamento aceito. Pedido criado.";
  void carregar();
  void carregarOpcoes();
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
.cartao,
ul {
  display: grid;
  gap: 1.1rem;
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

header .discreto {
  font-size: 0.875rem;
  overflow-wrap: anywhere;
}

.andamento {
  display: grid;
  grid-template-columns: repeat(5, 1fr);
  gap: 4px;
  margin: 0;
  padding: 0;
  list-style: none;
}

.andamento li {
  padding-top: 0.45rem;
  border-top: 6px solid var(--linha);
  color: var(--tinta-suave);
  font-size: 0.8125rem;
  line-height: 1.25;
}

.andamento .feita {
  border-color: var(--verde);
  color: var(--tinta);
  font-weight: 600;
}

ul {
  gap: 0.45rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

ul li {
  display: flex;
  gap: 1rem;
  justify-content: space-between;
}

.total {
  margin-top: 0.3rem;
  padding-top: 0.7rem;
  border-top: 1px solid var(--linha);
  font-weight: 600;
}

.total strong {
  font-family: var(--fonte-titulo);
  font-size: 1.25rem;
}

.combinar {
  padding: 0.7rem 0.9rem;
  border-radius: var(--raio-campo);
  background: var(--laranja-claro);
}

.acoes,
.confirmar {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  align-items: center;
}
</style>
