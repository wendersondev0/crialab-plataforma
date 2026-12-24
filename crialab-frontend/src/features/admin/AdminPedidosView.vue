<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header>
        <p class="olho">Administração</p>
        <h1>Pedidos</h1>
        <p class="intro">Acompanhe status, recibo e a nota de cada pedido.</p>
      </header>
      <nav class="abas" aria-label="Pedidos">
        <RouterLink to="/admin/pedidos">Pedidos</RouterLink>
        <RouterLink to="/admin/fiscal">Fiscal</RouterLink>
        <RouterLink to="/admin/os">OS</RouterLink>
        <RouterLink to="/admin/orcamentos">Orçamentos</RouterLink>
      </nav>
      <p v-if="carregando">Carregando os pedidos...</p>
      <p v-else-if="semAcesso" class="aviso" role="alert">Você não tem acesso a esta área.</p>
      <p v-else-if="erro && !pedidos.length" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else>
        <p v-if="ok" class="ok" role="status">{{ ok }}</p>
        <p v-if="erro" class="aviso" role="alert">{{ erro }}</p>
        <p v-if="!pedidos.length" class="vazio">Nenhum pedido ainda.</p>
        <article v-for="pedido in pedidos" :key="pedido.id" class="cartao">
          <div class="topo">
            <div>
              <strong>{{ pedido.id }}</strong>
              <button type="button" class="linha" @click="copiar(pedido.id)">{{ copiado === pedido.id ? "Copiado" : "Copiar ID" }}</button>
              <p class="intro">{{ quando(pedido.criadoEm) }} · {{ pedido.forma }} · CEP {{ pedido.cep }}</p>
            </div>
            <span>{{ pedido.status }}</span>
          </div>
          <p>Total {{ moeda(pedido.total) }} · Líquido {{ moeda(pedido.liquido) }}</p>
          <p class="intro">{{ itens(pedido) || "Sem itens" }}</p>
          <p class="intro">Nota fiscal: {{ pedido.nota.trim() ? pedido.nota : "pendente de transmissão" }}</p>
          <form class="linha-form" @submit.prevent="statusDe(pedido)">
            <label>Status
              <select v-model="pedido.statusEdit">
                <option v-for="status in statuses" :key="status" :value="status">{{ status }}</option>
              </select>
            </label>
            <button class="botao" type="submit" :disabled="agindo === pedido.id">Atualizar</button>
          </form>
          <form class="linha-form" @submit.prevent="notaDe(pedido)">
            <label>Nota / observação
              <input v-model="pedido.notaEdit" placeholder="pendente, transmitida…" />
            </label>
            <button class="linha" type="submit" :disabled="agindo === pedido.id">Salvar nota</button>
          </form>
          <RouterLink class="linha" :to="`/recibo/${pedido.id}`">Recibo</RouterLink>
          <RouterLink v-if="pedido.temOs || pedido.temPersonalizado" class="linha" :to="`/admin/os/${pedido.id}`">Ordem de serviço</RouterLink>
        </article>
        <h2>Personalizados aguardando preço</h2>
        <p v-if="!orcamentos.length" class="intro">Nenhum personalizado pendente.</p>
        <form v-for="orcamento in orcamentos" :key="orcamento.id" class="cartao" @submit.prevent="responder(orcamento)">
          <div class="topo">
            <strong>{{ orcamento.titulo }}</strong>
            <span>{{ orcamento.status }}</span>
          </div>
          <p>{{ orcamento.detalhes }}</p>
          <label>Valor (R$)
            <input v-model="orcamento.valorEdit" type="number" min="0" step="0.01" required />
          </label>
          <button class="botao" type="submit" :disabled="agindo === orcamento.id">Devolver o valor</button>
        </form>
      </template>
    </template>
  </main>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { lerToken } from "../loja/sessao";
import { requisitar } from "../../shared/http";

interface Linha { titulo: string; quantidade: number; cor: string | null; tamanho: string | null; detalhes: string }
interface Pedido {
  id: string;
  status: string;
  criadoEm: string;
  forma: string;
  cep: string;
  total: number;
  liquido: number;
  nota: string;
  temOs: boolean;
  temPersonalizado: boolean;
  itens: Linha[];
  statusEdit: string;
  notaEdit: string;
}

const statuses = ["novo", "aguardando pagamento", "pago", "em produção", "enviado", "entregue", "cancelado", "devolvido"];
const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const semAcesso = ref(false);
const erro = ref("");
const ok = ref("");
const agindo = ref("");
const copiado = ref("");
const pedidos = ref<Pedido[]>([]);
const orcamentos = ref<Orcamento[]>([]);

interface Orcamento {
  id: string;
  titulo: string;
  status: string;
  detalhes: string;
  valor: number | null;
  valorEdit: string;
}

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function quando(iso: string) {
  const data = new Date(iso);
  const parte = (numero: number) => String(numero).padStart(2, "0");
  return `${parte(data.getDate())}/${parte(data.getMonth() + 1)}/${data.getFullYear()} ${parte(data.getHours())}:${parte(data.getMinutes())}`;
}

function itens(pedido: Pedido) {
  return pedido.itens.map((item) => {
    const escolhas = item.detalhes || [item.cor, item.tamanho].filter(Boolean).join(" ");
    return `${item.titulo} × ${item.quantidade}${escolhas ? ` (${escolhas})` : ""}`;
  }).join(", ");
}

async function copiar(id: string) {
  try {
    await navigator.clipboard.writeText(id);
    copiado.value = id;
    window.setTimeout(() => { if (copiado.value === id) copiado.value = ""; }, 1200);
  } catch {
    erro.value = "Não foi possível copiar o identificador.";
  }
}

async function carregar() {
  erro.value = "";
  semAcesso.value = false;
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/admin/pedidos", { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (resposta.status === 403) {
      semAcesso.value = true;
      return;
    }
    if (!resposta.ok) throw new Error("pedidos");
    const corpo = (await resposta.json()) as {
      pedidos?: Omit<Pedido, "statusEdit" | "notaEdit">[];
      orcamentos?: Omit<Orcamento, "valorEdit">[];
    };
    pedidos.value = (corpo.pedidos ?? []).map((pedido) => ({ ...pedido, statusEdit: pedido.status, notaEdit: pedido.nota }));
    orcamentos.value = (corpo.orcamentos ?? []).map((orcamento) => ({
      ...orcamento,
      valorEdit: orcamento.valor == null ? "" : String(orcamento.valor),
    }));
  } catch {
    erro.value = "Não foi possível carregar os pedidos.";
  } finally {
    carregando.value = false;
  }
}

async function statusDe(pedido: Pedido) {
  ok.value = "";
  erro.value = "";
  agindo.value = pedido.id;
  try {
    const resposta = await requisitar(`/api/admin/pedidos/${pedido.id}/status`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}`, "Content-Type": "application/json" },
      body: JSON.stringify({ status: pedido.statusEdit }),
    });
    if (!resposta.ok) throw new Error("status");
    ok.value = "Status atualizado.";
    await carregar();
  } catch {
    erro.value = "Não foi possível atualizar o status.";
  } finally {
    agindo.value = "";
  }
}

async function notaDe(pedido: Pedido) {
  ok.value = "";
  erro.value = "";
  agindo.value = pedido.id;
  try {
    const resposta = await requisitar(`/api/admin/pedidos/${pedido.id}/nota`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}`, "Content-Type": "application/json" },
      body: JSON.stringify({ nota: pedido.notaEdit }),
    });
    if (!resposta.ok) throw new Error("nota");
    ok.value = "Nota salva.";
    await carregar();
  } catch {
    erro.value = "Não foi possível salvar a nota.";
  } finally {
    agindo.value = "";
  }
}

async function responder(orcamento: Orcamento) {
  ok.value = "";
  erro.value = "";
  agindo.value = orcamento.id;
  try {
    const resposta = await requisitar(`/api/admin/pedidos/orcamentos/${orcamento.id}/responder`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}`, "Content-Type": "application/json" },
      body: JSON.stringify({ valor: Number(orcamento.valorEdit) }),
    });
    if (!resposta.ok) throw new Error("orcamento");
    ok.value = "Valor devolvido ao cliente.";
    await carregar();
  } catch {
    erro.value = "Não foi possível devolver o valor.";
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
</script>

<style scoped>
.miolo { width: min(860px, calc(100% - 2rem)); margin: 0 auto; padding: 1.5rem 0 2.5rem; color: #1b2430; font-family: "Segoe UI", sans-serif; }
.abas { display: flex; flex-wrap: wrap; gap: 0.4rem; margin: 1rem 0; }
.abas a { display: inline-flex; align-items: center; min-height: 44px; padding: 0 0.9rem; border-radius: 999px; color: #0f6e6e; font-weight: 800; text-decoration: none; }
.abas a[aria-current="page"] { background: #e8772a; color: #fff; }
.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }
.cartao, .vazio { display: grid; gap: 0.55rem; margin: 0.75rem 0; padding: 1rem; border-radius: 18px; background: #fff; }
.topo, .linha-form { display: flex; flex-wrap: wrap; gap: 0.6rem; align-items: end; justify-content: space-between; }
label { display: grid; gap: 0.3rem; font-weight: 700; flex: 1; }
input, select { min-height: 44px; padding: 0.45rem 0.7rem; border: 1px solid #eadfce; border-radius: 12px; font: inherit; }
.botao, .linha { display: inline-flex; align-items: center; min-height: 44px; border: 0; border-radius: 999px; padding: 0 1rem; font: inherit; font-weight: 800; cursor: pointer; text-decoration: none; }
.botao { background: #e8772a; color: #fff; }
.linha { background: transparent; color: #0f6e6e; }
.aviso { color: #9b2c2c; }
.ok { color: #0f6e6e; font-weight: 800; }
button:disabled { opacity: 0.7; }
</style>
