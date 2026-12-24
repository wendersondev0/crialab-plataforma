<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Compras</p>
          <h1>Meus pedidos</h1>
          <p class="intro">Acompanhe o status, pague, cancele, peça devolução ou abra o recibo.</p>
        </div>
        <RouterLink class="linha" to="/conta">Minha conta</RouterLink>
      </header>

      <nav class="kpis" aria-label="Filtros">
        <RouterLink v-for="item in filtros" :key="item.id" :to="{ path: '/conta/pedidos', query: { filtro: item.id } }" custom v-slot="{ href, navigate }">
          <a :href="href" :aria-current="filtro === item.id ? 'page' : undefined" @click="navigate">
            <strong>{{ item.total }}</strong>
            <span>{{ item.nome }}</span>
          </a>
        </RouterLink>
      </nav>

      <p v-if="carregando">Carregando os pedidos...</p>
      <p v-else-if="erro" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else>
        <p v-if="ok" class="ok" role="status">{{ ok }}</p>
        <p v-if="!pedidos.length" class="vazio">
          {{ total === 0 ? "Nenhum pedido por aqui." : "Nenhum pedido nesse filtro." }}
          <RouterLink class="botao" to="/produtos">Ver produtos</RouterLink>
        </p>
        <article v-for="pedido in pedidos" :key="pedido.id" class="cartao">
          <div class="topo">
            <div>
              <strong>{{ pedido.id }}</strong>
              <p class="intro">{{ quando(pedido.criadoEm) }}{{ pedido.forma ? ` · ${pedido.forma}` : "" }}</p>
            </div>
            <span class="selo">{{ pedido.status }}</span>
          </div>
          <p v-if="!pedido.itens.length">Sem itens</p>
          <ul v-else>
            <li v-for="item in pedido.itens" :key="item.id">
              <span>{{ item.titulo }} × {{ item.quantidade }}</span>
              <strong>{{ moeda(item.totalLinha) }}</strong>
            </li>
          </ul>
          <p v-if="pedido.endereco" class="intro">Entrega: {{ pedido.endereco }}{{ pedido.cep ? ` · CEP ${pedido.cep}` : "" }}</p>
          <p v-if="pedido.freteCobrado > 0 || pedido.freteNome" class="intro">{{ pedido.freteNome || "Frete" }} · {{ moeda(pedido.freteCobrado) }}</p>
          <p class="total"><span>Total</span><strong>{{ moeda(pedido.total) }}</strong></p>
          <div class="acoes">
            <button v-if="simulaPagamento && aberto(pedido.status)" type="button" class="botao" :disabled="agindo === pedido.id" @click="agir(pedido.id, 'pagar')">Simular pagamento</button>
            <p v-if="!simulaPagamento && aberto(pedido.status)" class="intro">Combinamos o pagamento pelo contato da loja.</p>
            <button v-if="aberto(pedido.status)" type="button" class="linha" :disabled="agindo === pedido.id" @click="agir(pedido.id, 'cancelar')">Cancelar</button>
            <button v-if="pedido.status === 'entregue'" type="button" class="linha" :disabled="agindo === pedido.id" @click="agir(pedido.id, 'devolver')">Pedir devolução</button>
            <RouterLink v-if="recibo(pedido.status)" class="linha" :to="`/recibo/${pedido.id}`">Recibo</RouterLink>
          </div>
        </article>
      </template>
    </template>
  </main>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { lerToken } from "./sessao";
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

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function quando(iso: string) {
  const data = new Date(iso);
  const parte = (numero: number) => String(numero).padStart(2, "0");
  return `${parte(data.getDate())}/${parte(data.getMonth() + 1)}/${data.getFullYear()} ${parte(data.getHours())}:${parte(data.getMinutes())}`;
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
.miolo {
  width: min(720px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.5rem 0 2.5rem;
  color: #1b2430;
  font-family: "Segoe UI", sans-serif;
}

.cabeca,
.topo,
.acoes,
.total {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  align-items: center;
  justify-content: space-between;
}

.olho {
  margin: 0;
  color: #c65a12;
  font-weight: 800;
}

h1 {
  margin: 0.15rem 0 0;
}

.intro {
  color: #5c6b7a;
}

.kpis {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(120px, 1fr));
  gap: 0.5rem;
  margin: 1rem 0;
}

.kpis a,
.cartao,
.vazio {
  border-radius: 18px;
  background: #fff;
}

.kpis a {
  display: grid;
  min-height: 64px;
  padding: 0.55rem 0.75rem;
  color: inherit;
  text-decoration: none;
}

.kpis a[aria-current="page"] {
  outline: 2px solid #e8772a;
}

.cartao,
.vazio {
  display: grid;
  gap: 0.55rem;
  margin-bottom: 0.85rem;
  padding: 1rem;
}

ul {
  display: grid;
  gap: 0.35rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

li {
  display: flex;
  justify-content: space-between;
  gap: 0.75rem;
}

.selo {
  padding: 0.2rem 0.55rem;
  border-radius: 999px;
  background: #f7f4ee;
  font-weight: 800;
}

.botao,
.linha,
.aviso button {
  min-height: 44px;
  border: 0;
  border-radius: 999px;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.botao,
.aviso button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  padding: 0 1rem;
  background: #e8772a;
  color: #fff;
  text-decoration: none;
}

.linha {
  display: inline-flex;
  align-items: center;
  padding: 0 1rem;
  background: transparent;
  color: #0f6e6e;
  text-decoration: none;
}

.aviso {
  color: #9b2c2c;
}

.ok {
  color: #0f6e6e;
  font-weight: 800;
}

.botao:disabled,
.linha:disabled {
  opacity: 0.7;
  cursor: wait;
}
</style>
