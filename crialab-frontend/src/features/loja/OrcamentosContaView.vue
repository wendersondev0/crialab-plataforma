<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Conta</p>
          <h1>Orçamentos</h1>
          <p class="intro">Acompanhe propostas da oficina, aceite ou recuse o valor.</p>
        </div>
        <RouterLink class="linha" to="/conta">Minha conta</RouterLink>
      </header>
      <nav class="kpis" aria-label="Filtros">
        <RouterLink v-for="item in filtros" :key="item.id" :to="{ path: '/conta/orcamentos', query: { filtro: item.id } }" custom v-slot="{ href, navigate }">
          <a :href="href" :aria-current="filtro === item.id ? 'page' : undefined" @click="navigate">
            <strong>{{ item.total }}</strong>
            <span>{{ item.nome }}</span>
          </a>
        </RouterLink>
      </nav>
      <p v-if="carregando">Carregando os orçamentos...</p>
      <p v-else-if="erro" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else>
        <p v-if="ok" class="ok" role="status">{{ ok }}</p>
        <p v-if="!orcamentos.length" class="vazio">
          {{ total === 0 ? "Nenhum orçamento." : "Nenhum orçamento nesse filtro." }}
          <RouterLink class="botao" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'personalizado' } }">Ver personalizados</RouterLink>
        </p>
        <article v-for="item in orcamentos" :key="item.id" class="cartao">
          <div class="topo">
            <div>
              <strong>{{ item.titulo }}</strong>
              <p class="intro">{{ quando(item.criadoEm) }}</p>
            </div>
            <span class="selo">{{ item.status }}</span>
          </div>
          <p>{{ item.detalhes }}</p>
          <p v-if="item.valor == null" class="intro">Aguardando o valor da oficina.</p>
          <p v-else class="total"><span>Valor proposto</span><strong>{{ moeda(item.valor) }}</strong></p>
          <div class="acoes">
            <RouterLink class="linha" :to="`/produto/${item.produtoId}`">Ver produto</RouterLink>
            <button v-if="pode(item)" type="button" class="botao" :disabled="agindo === item.id" @click="agir(item.id, 'aceitar')">Aceitar {{ moeda(item.valor || 0) }}</button>
            <button v-if="pode(item)" type="button" class="linha" :disabled="agindo === item.id" @click="agir(item.id, 'recusar')">Recusar</button>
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

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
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

.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }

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

.kpis a[aria-current="page"] { outline: 2px solid #e8772a; }

.cartao,
.vazio {
  display: grid;
  gap: 0.55rem;
  margin-bottom: 0.85rem;
  padding: 1rem;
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

.aviso { color: #9b2c2c; }
.ok { color: #0f6e6e; font-weight: 800; }
.botao:disabled,
.linha:disabled { opacity: 0.7; cursor: wait; }
</style>
