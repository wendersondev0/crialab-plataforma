<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Administração</p>
          <h1>{{ detalhe ? "Ordem de serviço" : "Ordens de serviço" }}</h1>
          <p class="intro">OS ligadas a pedidos personalizados ou sob demanda.</p>
        </div>
        <RouterLink class="linha" to="/admin/pedidos">Voltar aos pedidos</RouterLink>
      </header>
      <p v-if="carregando">Carregando as ordens...</p>
      <p v-else-if="semAcesso" class="aviso" role="alert">Você não tem acesso a esta área.</p>
      <p v-else-if="naoEncontrado" class="aviso" role="alert">Pedido não encontrado.</p>
      <p v-else-if="erro" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else-if="detalhe">
        <article class="cartao">
          <strong>{{ detalhe.id }}</strong>
          <p v-if="!detalhe.itens.length">Sem itens</p>
          <p v-for="(item, indice) in detalhe.itens" :key="indice">
            {{ item.titulo }} · {{ moeda(item.precoUnitario) }} × {{ item.quantidade }}
          </p>
          <p>Status do pedido: {{ detalhe.statusPedido }}</p>
          <p>Status da OS: {{ detalhe.statusOs || "não aberta" }} · insumo {{ detalhe.insumoBaixado ? "baixado" : "pendente" }}</p>
          <p v-if="ok" role="status">{{ ok }}</p>
          <div class="acoes">
            <button v-if="!detalhe.statusOs" class="linha" type="button" :disabled="abrindo" @click="abrir">Abrir OS</button>
            <button v-if="detalhe.statusOs !== 'concluida'" class="botao" type="button" :disabled="concluindo" @click="concluir">Concluir ordem</button>
            <RouterLink class="linha" :to="`/recibo/${detalhe.id}`">Recibo</RouterLink>
          </div>
        </article>
      </template>
      <template v-else>
        <p v-if="!lista.length" class="vazio">Nenhuma OS pendente.</p>
        <article v-for="item in lista" :key="item.id" class="cartao linha-lista">
          <div>
            <strong>{{ item.id }}</strong>
            <p class="intro">{{ item.statusPedido }} · OS {{ item.statusOs || "sem OS" }}</p>
          </div>
          <RouterLink class="linha" :to="`/admin/os/${item.id}`">Abrir</RouterLink>
        </article>
      </template>
    </template>
  </main>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { lerToken } from "../loja/sessao";
import { requisitar } from "../../shared/http";

interface ItemLista { id: string; statusPedido: string; statusOs: string | null }
interface Item { titulo: string; precoUnitario: number; quantidade: number }
interface Detalhe { id: string; statusPedido: string; statusOs: string | null; insumoBaixado: boolean; itens: Item[] }

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const semAcesso = ref(false);
const naoEncontrado = ref(false);
const erro = ref("");
const abrindo = ref(false);
const concluindo = ref(false);
const ok = ref("");
const lista = ref<ItemLista[]>([]);
const detalhe = ref<Detalhe | null>(null);
const id = computed(() => typeof rota.params.id === "string" ? rota.params.id : "");

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

async function carregar() {
  erro.value = "";
  semAcesso.value = false;
  naoEncontrado.value = false;
  carregando.value = true;
  detalhe.value = null;
  try {
    const caminho = id.value ? `/api/admin/os/${id.value}` : "/api/admin/os";
    const resposta = await requisitar(caminho, { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (resposta.status === 403) {
      semAcesso.value = true;
      return;
    }
    if (resposta.status === 404) {
      naoEncontrado.value = true;
      return;
    }
    if (!resposta.ok) throw new Error("os");
    if (id.value) detalhe.value = (await resposta.json()) as Detalhe;
    else lista.value = ((await resposta.json()) as { itens?: ItemLista[] }).itens ?? [];
  } catch {
    erro.value = "Não foi possível carregar as ordens.";
  } finally {
    carregando.value = false;
  }
}

async function abrir() {
  if (!id.value) return;
  abrindo.value = true;
  erro.value = "";
  ok.value = "";
  try {
    const resposta = await requisitar(`/api/admin/os/${id.value}/abrir`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) throw new Error("abrir");
    await carregar();
  } catch {
    erro.value = "Não foi possível abrir a OS.";
  } finally {
    abrindo.value = false;
  }
}

async function concluir() {
  if (!id.value) return;
  concluindo.value = true;
  erro.value = "";
  ok.value = "";
  try {
    const resposta = await requisitar(`/api/admin/os/${id.value}/concluir`, {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) throw new Error("concluir");
    await carregar();
    ok.value = "Ordem concluída.";
  } catch {
    erro.value = "Não foi possível concluir a ordem.";
  } finally {
    concluindo.value = false;
  }
}

onMounted(() => {
  if (!token.value) {
    void router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
    return;
  }
  void carregar();
});

watch(id, () => {
  if (lerToken()) void carregar();
});
</script>

<style scoped>
.miolo { width: min(860px, calc(100% - 2rem)); margin: 0 auto; padding: 1.5rem 0 2.5rem; color: #1b2430; font-family: "Segoe UI", sans-serif; }
.cabeca, .linha-lista, .acoes { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; }
.cabeca, .linha-lista { justify-content: space-between; }
.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }
.cartao, .vazio { display: grid; gap: 0.45rem; margin: 0.75rem 0; padding: 1rem; border-radius: 18px; background: #fff; }
.botao, .linha { display: inline-flex; align-items: center; min-height: 44px; border: 0; border-radius: 999px; padding: 0 1rem; font: inherit; font-weight: 800; cursor: pointer; text-decoration: none; }
.botao { background: #e8772a; color: #fff; }
.linha { background: transparent; color: #0f6e6e; }
.aviso { color: #9b2c2c; }
button:disabled { opacity: 0.7; }
</style>
