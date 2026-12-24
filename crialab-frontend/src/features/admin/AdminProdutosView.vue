<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Administração</p>
          <h1>Gestão de produtos</h1>
          <p class="intro">Pronta entrega, sob demanda e personalizados no mesmo lugar. Filtre por modalidade, ordene e gerencie a peça sem sair da lista.</p>
        </div>
        <div class="acoes">
          <RouterLink class="linha" to="/admin/pedidos">Pedidos</RouterLink>
          <RouterLink class="botao" to="/admin/produtos/novo">Novo produto</RouterLink>
        </div>
      </header>

      <p v-if="carregando">Carregando os produtos...</p>
      <p v-else-if="semAcesso" class="aviso" role="alert">Você não tem acesso a esta área.</p>
      <p v-else-if="erro && !dados" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else-if="dados">
        <nav class="kpis" aria-label="Modalidades">
          <a v-for="item in kpis" :key="item.id" :href="item.href" :aria-current="modalidade === item.id ? 'page' : undefined" @click.prevent="ir(item.id)">
            <strong>{{ item.total }}</strong>
            <span>{{ item.nome }}</span>
          </a>
        </nav>
        <form class="filtros" @submit.prevent="filtrar">
          <label>
            Busca
            <input v-model="texto" type="search" placeholder="Buscar peça" />
          </label>
          <label>
            Situação
            <select v-model="situacao">
              <option value="">Todas</option>
              <option value="publicado">Publicado</option>
              <option value="pausado">Pausado</option>
            </select>
          </label>
          <label>
            Ordenar
            <select v-model="ordem">
              <option value="titulo">Título</option>
              <option value="situacao">Situação</option>
              <option value="preco">Preço</option>
              <option value="estoque">Estoque</option>
              <option value="vendas">Vendas</option>
            </select>
          </label>
          <label>
            Direção
            <select v-model="desc">
              <option value="false">Crescente</option>
              <option value="true">Decrescente</option>
            </select>
          </label>
          <button class="botao" type="submit">Filtrar</button>
        </form>
        <p v-if="ok" class="ok" role="status">{{ ok }}</p>
        <p v-if="erro" class="aviso" role="alert">{{ erro }}</p>
        <p class="resumo">{{ resumo }}</p>
        <p v-if="!dados.produtos.length" class="vazio">Nenhuma peça nesta vista.</p>
        <article v-for="peca in dados.produtos" :key="peca.id" class="cartao">
          <img v-if="peca.foto" :src="caminhoMidia(peca.foto)" alt="" />
          <div v-else class="sem-foto">Sem foto</div>
          <div>
            <p class="topo"><span>{{ peca.modalidadeNome }}</span><span>{{ peca.situacao }}</span></p>
            <h2>{{ peca.titulo }}</h2>
            <p class="intro">{{ peca.categoriaNome }} · {{ quando(peca.criadoEm) }}</p>
            <p>
              <strong>{{ moeda(peca.preco) }}</strong>
              {{ peca.modalidadeId === "personalizado" ? "Preço médio" : `Estoque ${peca.estoque}` }}
              · {{ peca.vendas }} vendas
            </p>
            <div class="acoes">
              <RouterLink class="linha" :to="`/admin/produtos/${peca.id}`">Editar</RouterLink>
              <button type="button" class="linha" :disabled="agindo === peca.id" @click="duplicar(peca.id)">Duplicar</button>
              <button v-if="peca.situacao === 'publicado'" type="button" class="linha" :disabled="agindo === peca.id" @click="situacaoDe(peca.id, 'pausar')">Pausar</button>
              <button v-else type="button" class="linha" :disabled="agindo === peca.id" @click="situacaoDe(peca.id, 'publicar')">Publicar</button>
              <button v-if="confirmando !== peca.id" type="button" class="linha perigo" @click="confirmando = peca.id">Excluir</button>
              <template v-else>
                <span>Excluir esta peça?</span>
                <button type="button" class="botao" :disabled="agindo === peca.id" @click="excluir(peca.id)">Confirmar</button>
                <button type="button" class="linha" @click="confirmando = ''">Cancelar</button>
              </template>
            </div>
          </div>
        </article>
      </template>
    </template>
  </main>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { caminhoMidia } from "../loja/home";
import { lerToken } from "../loja/sessao";
import { requisitar } from "../../shared/http";

interface Peca {
  id: string;
  titulo: string;
  modalidadeId: string;
  modalidadeNome: string;
  categoriaNome: string;
  criadoEm: string;
  preco: number;
  estoque: number;
  vendas: number;
  situacao: string;
  foto: string | null;
}

interface Lista {
  totalTodos: number;
  totalPronta: number;
  totalDemanda: number;
  totalPers: number;
  quantidade: number;
  produtos: Peca[];
}

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const semAcesso = ref(false);
const erro = ref("");
const ok = ref("");
const agindo = ref("");
const confirmando = ref("");
const dados = ref<Lista | null>(null);
const texto = ref(typeof rota.query.q === "string" ? rota.query.q : "");
const situacao = ref(typeof rota.query.situacao === "string" ? rota.query.situacao : "");
const ordem = ref(typeof rota.query.ordem === "string" ? rota.query.ordem : "titulo");
const desc = ref(rota.query.desc === "true" ? "true" : "false");
const modalidade = computed(() => (typeof rota.query.modalidade === "string" ? rota.query.modalidade : ""));
const kpis = computed(() => [
  { id: "", nome: "Todas", total: dados.value?.totalTodos ?? 0, href: "#" },
  { id: "pronta-entrega", nome: "Pronta Entrega", total: dados.value?.totalPronta ?? 0, href: "#" },
  { id: "sob-demanda", nome: "Sob Demanda", total: dados.value?.totalDemanda ?? 0, href: "#" },
  { id: "personalizado", nome: "Personalizados", total: dados.value?.totalPers ?? 0, href: "#" },
]);
const resumo = computed(() => {
  const n = dados.value?.quantidade ?? 0;
  return n === 1 ? "1 peça nesta vista" : `${n} peças nesta vista`;
});

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function quando(iso: string) {
  const [ano, mes, dia] = iso.slice(0, 10).split("-");
  return `${dia}/${mes}/${ano}`;
}

function consulta() {
  const params = new URLSearchParams();
  if (texto.value.trim()) params.set("q", texto.value.trim());
  if (modalidade.value) params.set("modalidade", modalidade.value);
  if (situacao.value) params.set("situacao", situacao.value);
  params.set("ordem", ordem.value || "titulo");
  params.set("desc", desc.value);
  return params.toString();
}

async function carregar() {
  erro.value = "";
  semAcesso.value = false;
  carregando.value = true;
  try {
    const resposta = await requisitar(`/api/admin/produtos?${consulta()}`, {
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (resposta.status === 403) {
      semAcesso.value = true;
      dados.value = null;
      return;
    }
    if (!resposta.ok) throw new Error("lista");
    dados.value = (await resposta.json()) as Lista;
  } catch {
    erro.value = "Não foi possível carregar os produtos.";
  } finally {
    carregando.value = false;
  }
}

function queryAtual() {
  return {
    q: texto.value.trim() || undefined,
    modalidade: modalidade.value || undefined,
    situacao: situacao.value || undefined,
    ordem: ordem.value,
    desc: desc.value,
  };
}

async function filtrar() {
  ok.value = "";
  await router.replace({ path: "/admin/produtos", query: queryAtual() });
}

async function ir(id: string) {
  ok.value = "";
  await router.replace({
    path: "/admin/produtos",
    query: { ...queryAtual(), modalidade: id || undefined },
  });
}

async function situacaoDe(id: string, acao: "pausar" | "publicar") {
  ok.value = "";
  erro.value = "";
  agindo.value = id;
  try {
    const resposta = await requisitar(`/api/admin/produtos/${id}/${acao}`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) throw new Error(acao);
    ok.value = acao === "pausar" ? "Peça pausada." : "Peça publicada.";
    await carregar();
  } catch {
    erro.value = acao === "pausar" ? "Não foi possível pausar a peça." : "Não foi possível publicar a peça.";
  } finally {
    agindo.value = "";
  }
}

async function duplicar(id: string) {
  ok.value = "";
  erro.value = "";
  agindo.value = id;
  try {
    const resposta = await requisitar(`/api/admin/produtos/${id}/duplicar`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) throw new Error("duplicar");
    ok.value = "Peça duplicada.";
    await carregar();
  } catch {
    erro.value = "Não foi possível duplicar a peça.";
  } finally {
    agindo.value = "";
  }
}

async function excluir(id: string) {
  ok.value = "";
  erro.value = "";
  agindo.value = id;
  try {
    const resposta = await requisitar(`/api/admin/produtos/${id}`, {
      method: "DELETE",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) {
      const corpo = (await resposta.json().catch(() => null)) as { erros?: string[] } | null;
      erro.value = corpo?.erros?.find((item) => item.trim()) || "Não foi possível excluir a peça.";
      return;
    }
    confirmando.value = "";
    ok.value = "Peça excluída.";
    await carregar();
  } catch {
    erro.value = "Não foi possível excluir a peça.";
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

watch(() => rota.fullPath, () => {
  texto.value = typeof rota.query.q === "string" ? rota.query.q : "";
  situacao.value = typeof rota.query.situacao === "string" ? rota.query.situacao : "";
  ordem.value = typeof rota.query.ordem === "string" ? rota.query.ordem : "titulo";
  desc.value = rota.query.desc === "true" ? "true" : "false";
  if (lerToken()) void carregar();
});
</script>

<style scoped>
.miolo {
  width: min(960px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.5rem 0 2.5rem;
  color: #1b2430;
  font-family: "Segoe UI", sans-serif;
}

.cabeca {
  display: flex;
  flex-wrap: wrap;
  gap: 1rem;
  align-items: start;
  justify-content: space-between;
}

.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1, h2 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }

.kpis, .filtros {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
  gap: 0.5rem;
  margin: 1rem 0;
}

.kpis a, .cartao, .vazio {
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

.filtros label { display: grid; gap: 0.3rem; font-weight: 700; }
input, select {
  min-height: 44px;
  padding: 0.45rem 0.7rem;
  border: 1px solid #eadfce;
  border-radius: 12px;
  font: inherit;
}

.cartao {
  display: grid;
  grid-template-columns: 96px 1fr;
  gap: 0.85rem;
  margin-bottom: 0.75rem;
  padding: 0.85rem;
}

img, .sem-foto {
  width: 96px;
  height: 96px;
  border-radius: 12px;
  object-fit: cover;
  background: #f7f4ee;
}

.sem-foto { display: grid; place-items: center; color: #5c6b7a; font-size: 0.85rem; }
.topo { display: flex; gap: 0.5rem; font-weight: 800; }
.acoes { display: flex; flex-wrap: wrap; gap: 0.4rem; align-items: center; }

.botao, .linha {
  display: inline-flex;
  align-items: center;
  min-height: 44px;
  border: 0;
  border-radius: 999px;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
  text-decoration: none;
}

.botao { padding: 0 1rem; background: #e8772a; color: #fff; }
.linha { padding: 0 0.9rem; background: transparent; color: #0f6e6e; }
.perigo { color: #9b2c2c; }
.aviso { color: #9b2c2c; }
.ok { color: #0f6e6e; font-weight: 800; }
button:disabled { opacity: 0.7; cursor: wait; }

@media (max-width: 640px) {
  .cartao { grid-template-columns: 1fr; }
}
</style>
