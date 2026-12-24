<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header>
        <p class="olho">Administração</p>
        <h1>Gestão fiscal</h1>
        <p class="intro">CNPJ {{ cnpj }} · recibos e revisão de nota (sem transmissão).</p>
      </header>
      <nav class="abas" aria-label="Pedidos">
        <RouterLink to="/admin/pedidos">Pedidos</RouterLink>
        <RouterLink to="/admin/fiscal">Fiscal</RouterLink>
        <RouterLink to="/admin/os">OS</RouterLink>
        <RouterLink to="/admin/orcamentos">Orçamentos</RouterLink>
      </nav>
      <p v-if="carregando">Carregando o fiscal...</p>
      <p v-else-if="semAcesso" class="aviso" role="alert">Você não tem acesso a esta área.</p>
      <p v-else-if="erro && !carregou" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else>
        <p v-if="ok" class="ok" role="status">{{ ok }}</p>
        <p v-if="erro" class="aviso" role="alert">{{ erro }}</p>
        <div class="kpis">
          <RouterLink to="/admin/fiscal" custom v-slot="{ href, navigate }">
            <a class="kpi" :href="href" :aria-current="kpiAtual() ? 'page' : undefined" @click="navigate"><strong>{{ totalPedidos }}</strong><span>Pedidos</span></a>
          </RouterLink>
          <RouterLink :to="{ path: '/admin/fiscal', query: { doc: 'recibo' } }" custom v-slot="{ href, navigate }">
            <a class="kpi" :href="href" :aria-current="kpiAtual({ doc: 'recibo' }) ? 'page' : undefined" @click="navigate"><strong>{{ comRecibo }}</strong><span>Com recibo</span></a>
          </RouterLink>
          <RouterLink :to="{ path: '/admin/fiscal', query: { doc: 'recibo', nota: 'pendente' } }" custom v-slot="{ href, navigate }">
            <a class="kpi alerta" :href="href" :aria-current="kpiAtual({ doc: 'recibo', nota: 'pendente' }) ? 'page' : undefined" @click="navigate"><strong>{{ pendentes }}</strong><span>Notas pendentes</span></a>
          </RouterLink>
          <RouterLink :to="{ path: '/admin/fiscal', query: { doc: 'recibo', nota: 'revisada' } }" custom v-slot="{ href, navigate }">
            <a class="kpi ok-kpi" :href="href" :aria-current="kpiAtual({ doc: 'recibo', nota: 'revisada' }) ? 'page' : undefined" @click="navigate"><strong>{{ revisadas }}</strong><span>Notas revisadas</span></a>
          </RouterLink>
          <article class="kpi"><strong>{{ moeda(totalComRecibo) }}</strong><span>Total com recibo</span></article>
        </div>
        <form class="filtros" @submit.prevent="filtrar">
          <label>Buscar<input v-model="q" type="search" placeholder="Pedido, item ou endereço"></label>
          <label>Status do pedido
            <select v-model="status">
              <option value="">Todos</option>
              <option v-for="item in statusLista" :key="item" :value="item">{{ item }}</option>
            </select>
          </label>
          <label>Documento
            <select v-model="doc">
              <option value="">Todos</option>
              <option value="recibo">Com recibo</option>
              <option value="sem-recibo">Sem recibo</option>
            </select>
          </label>
          <label>Nota fiscal
            <select v-model="nota">
              <option value="">Todas</option>
              <option value="pendente">Pendentes</option>
              <option value="revisada">Revisadas</option>
              <option value="nao_aplicavel">Sem nota</option>
            </select>
          </label>
          <label>Ordenar
            <select v-model="ordem">
              <option value="data">Mais recentes</option>
              <option value="valor">Maior valor</option>
              <option value="id">Pedido</option>
            </select>
          </label>
          <button class="botao" type="submit">Filtrar</button>
          <button class="linha" type="button" :disabled="baixando" @click="csv">CSV</button>
        </form>
        <p v-if="!itens.length" class="vazio">Nenhum pedido com esses filtros.</p>
        <article v-for="item in itens" :key="item.id" class="cartao">
          <div class="topo">
            <div>
              <strong>{{ item.id }}</strong>
              <button class="linha" type="button" @click="copiar(item.id)">{{ copiado === item.id ? "Copiado" : "Copiar ID" }}</button>
              <p class="intro">{{ quando(item.criadoEm) }} · {{ item.forma }}</p>
            </div>
            <div class="selos">
              <span>{{ item.status }}</span>
              <span>{{ rotulo(item.notaEstado) }}</span>
            </div>
          </div>
          <p>{{ linhas(item) }}</p>
          <p class="intro">{{ item.endereco }}</p>
          <p><strong>{{ moeda(item.total) }}</strong></p>
          <div class="acoes">
            <template v-if="item.temRecibo">
              <RouterLink class="botao" :to="`/recibo/${item.id}`">Abrir recibo</RouterLink>
              <button v-if="item.notaEstado === 'pendente'" class="linha" type="button" :disabled="agindo === item.id" @click="marcar(item.id, 'revisada')">Marcar revisada</button>
              <button v-if="item.notaEstado === 'revisada'" class="linha" type="button" :disabled="agindo === item.id" @click="marcar(item.id, 'pendente')">Voltar para pendente</button>
            </template>
            <span v-else class="aviso">Recibo liberado após o pagamento</span>
            <RouterLink class="linha" to="/admin/pedidos">Pedidos</RouterLink>
            <RouterLink v-if="item.personalizado" class="linha" :to="`/admin/os/${item.id}`">Ordem de serviço</RouterLink>
          </div>
        </article>
      </template>
    </template>
  </main>
</template>

<script setup lang="ts">
import { onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { lerToken } from "../loja/sessao";
import { requisitar } from "../../shared/http";

interface Linha { titulo: string; quantidade: number }
interface Item {
  id: string; criadoEm: string; forma: string; status: string; notaEstado: string;
  temRecibo: boolean; personalizado: boolean; endereco: string; total: number; itens: Linha[];
}

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const carregou = ref(false);
const baixando = ref(false);
const semAcesso = ref(false);
const erro = ref("");
const ok = ref("");
const avisoOk = ref("");
const agindo = ref("");
const copiado = ref("");
const cnpj = ref("—");
const totalPedidos = ref(0);
const comRecibo = ref(0);
const pendentes = ref(0);
const revisadas = ref(0);
const totalComRecibo = ref(0);
const statusLista = ref<string[]>([]);
const itens = ref<Item[]>([]);
const q = ref("");
const status = ref("");
const doc = ref("");
const nota = ref("");
const ordem = ref("data");

function texto(valor: unknown) {
  return typeof valor === "string" ? valor : "";
}

function kpiAtual(esperado: { doc?: string; nota?: string } = {}) {
  return texto(rota.query.q) === ""
    && texto(rota.query.status) === ""
    && texto(rota.query.doc) === (esperado.doc || "")
    && texto(rota.query.nota) === (esperado.nota || "")
    && texto(rota.query.ordem) === "";
}

function lerRota() {
  q.value = texto(rota.query.q);
  status.value = texto(rota.query.status);
  doc.value = texto(rota.query.doc);
  nota.value = texto(rota.query.nota);
  ordem.value = texto(rota.query.ordem) === "valor" || texto(rota.query.ordem) === "id" ? texto(rota.query.ordem) : "data";
}

function consulta() {
  const params = new URLSearchParams();
  if (q.value) params.set("q", q.value);
  if (status.value) params.set("status", status.value);
  if (doc.value) params.set("doc", doc.value);
  if (nota.value) params.set("nota", nota.value);
  if (ordem.value && ordem.value !== "data") params.set("ordem", ordem.value);
  const s = params.toString();
  return s ? `?${s}` : "";
}

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function quando(valor: string) {
  const [data, hora] = valor.split(" ");
  const [ano, mes, dia] = (data || "").split("-");
  return dia && mes && ano ? `${dia}/${mes}/${ano} ${hora || ""}`.trim() : valor;
}

function rotulo(estado: string) {
  if (estado === "revisada") return "Revisada · sem transmissão";
  if (estado === "nao_aplicavel") return "Sem nota neste status";
  return "Pendente de transmissão";
}

function linhas(item: Item) {
  return item.itens.map(linha => `${linha.titulo} × ${linha.quantidade}`).join(", ");
}

async function copiar(id: string) {
  if (navigator.clipboard) await navigator.clipboard.writeText(id);
  copiado.value = id;
  window.setTimeout(() => { if (copiado.value === id) copiado.value = ""; }, 1200);
}

async function carregar() {
  erro.value = "";
  semAcesso.value = false;
  carregando.value = true;
  lerRota();
  try {
    const resposta = await requisitar(`/api/admin/fiscal${consulta()}`, { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (resposta.status === 403) {
      semAcesso.value = true;
      return;
    }
    if (!resposta.ok) throw new Error("fiscal");
    const corpo = await resposta.json() as {
      cnpj?: string; totalPedidos?: number; comRecibo?: number; pendentes?: number; revisadas?: number;
      totalComRecibo?: number; status?: string[]; itens?: Item[];
    };
    cnpj.value = corpo.cnpj || "—";
    totalPedidos.value = corpo.totalPedidos ?? 0;
    comRecibo.value = corpo.comRecibo ?? 0;
    pendentes.value = corpo.pendentes ?? 0;
    revisadas.value = corpo.revisadas ?? 0;
    totalComRecibo.value = corpo.totalComRecibo ?? 0;
    statusLista.value = corpo.status ?? [];
    itens.value = corpo.itens ?? [];
    carregou.value = true;
    ok.value = avisoOk.value;
    avisoOk.value = "";
  } catch {
    erro.value = "Não foi possível carregar o fiscal.";
  } finally {
    carregando.value = false;
  }
}

async function filtrar() {
  const query: Record<string, string> = {};
  if (q.value.trim()) query.q = q.value.trim();
  if (status.value) query.status = status.value;
  if (doc.value) query.doc = doc.value;
  if (nota.value) query.nota = nota.value;
  if (ordem.value && ordem.value !== "data") query.ordem = ordem.value;
  await router.replace({ path: "/admin/fiscal", query });
}

async function marcar(id: string, proxima: string) {
  agindo.value = id;
  erro.value = "";
  ok.value = "";
  try {
    const resposta = await requisitar(`/api/admin/fiscal/${id}/nota`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}`, "Content-Type": "application/json" },
      body: JSON.stringify({ nota: proxima }),
    });
    if (resposta.status === 400) {
      const corpo = await resposta.json() as { erros?: string[] };
      erro.value = corpo.erros?.[0] || "Recibo liberado após o pagamento.";
      return;
    }
    if (!resposta.ok) throw new Error("nota");
    avisoOk.value = proxima === "revisada" ? "Nota marcada como revisada." : "Nota voltou para pendente.";
    const query = { ...rota.query };
    delete query.nota;
    const antes = rota.fullPath;
    await router.replace({ path: "/admin/fiscal", query });
    if (rota.fullPath === antes) await carregar();
  } catch {
    erro.value = "Não foi possível atualizar a nota.";
  } finally {
    agindo.value = "";
  }
}

async function csv() {
  baixando.value = true;
  erro.value = "";
  try {
    const resposta = await requisitar(`/api/admin/fiscal/csv${consulta()}`, { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (!resposta.ok) throw new Error("csv");
    const blob = await resposta.blob();
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    const dispo = resposta.headers.get("Content-Disposition") || "";
    const nome = /filename=\"?([^\";]+)\"?/.exec(dispo)?.[1] || "fiscal.csv";
    link.href = url;
    link.download = nome;
    link.click();
    URL.revokeObjectURL(url);
    ok.value = "CSV baixado.";
  } catch {
    erro.value = "Não foi possível baixar o CSV.";
  } finally {
    baixando.value = false;
  }
}

onMounted(() => {
  if (!token.value) {
    void router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
    return;
  }
  void carregar();
});

watch(() => rota.fullPath, () => {
  if (lerToken()) void carregar();
});
</script>

<style scoped>
.miolo { width: min(980px, calc(100% - 2rem)); margin: 0 auto; padding: 1.5rem 0 2.5rem; color: #1b2430; font-family: "Segoe UI", sans-serif; }
.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }
.abas, .kpis, .acoes, .topo, .selos { display: flex; flex-wrap: wrap; gap: 0.5rem; max-width: 100%; }
.filtros { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 11rem), 1fr)); align-items: end; gap: 0.5rem; max-width: 100%; }
.abas { margin: 1rem 0; }
.abas a, .kpi { display: inline-flex; align-items: center; min-height: 44px; padding: 0 0.9rem; border-radius: 999px; color: #0f6e6e; font-weight: 800; text-decoration: none; }
.abas a[aria-current="page"] { background: #e8772a; color: #fff; }
.kpis { align-items: stretch; }
.kpi { display: grid; gap: 0.15rem; min-width: 0; padding: 0.75rem 0.9rem; border-radius: 18px; background: #fff; color: #1b2430; text-decoration: none; }
.kpi strong { font-size: 1.15rem; }
.kpi span { color: #5c6b7a; font-weight: 700; }
.alerta { box-shadow: inset 0 0 0 2px #e7b15a; }
.ok-kpi { box-shadow: inset 0 0 0 2px #7dba8a; }
.filtros { margin: 1rem 0; }
label { display: grid; gap: 0.3rem; font-weight: 700; min-width: 0; }
input, select { width: 100%; min-width: 0; max-width: 100%; box-sizing: border-box; min-height: 44px; padding: 0.45rem 0.7rem; border: 1px solid #eadfce; border-radius: 12px; font: inherit; }
.cartao, .vazio { display: grid; gap: 0.45rem; margin: 0.75rem 0; padding: 1rem; border-radius: 18px; background: #fff; }
.topo { justify-content: space-between; }
.botao, .linha { display: inline-flex; align-items: center; min-height: 44px; border: 0; border-radius: 999px; padding: 0 1rem; font: inherit; font-weight: 800; cursor: pointer; text-decoration: none; }
.botao { background: #e8772a; color: #fff; }
.linha { background: transparent; color: #0f6e6e; }
.aviso { color: #9b2c2c; }
.ok { color: #0f6e6e; font-weight: 800; }
button:disabled { opacity: 0.7; }
</style>
