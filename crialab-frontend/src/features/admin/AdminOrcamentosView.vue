<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Administração</p>
          <h1>Orçamentos</h1>
          <p class="intro">Cálculos internos da oficina e pedidos de orçamento da loja.</p>
        </div>
        <button class="botao" type="button" :disabled="criando" @click="criar">Novo orçamento interno</button>
      </header>
      <p v-if="carregando">Carregando os orçamentos...</p>
      <p v-else-if="semAcesso" class="aviso" role="alert">Você não tem acesso a esta área.</p>
      <p v-else-if="erro" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="erro.includes('criar') ? criar() : carregar()">Tentar de novo</button>
      </p>
      <template v-else>
        <h2>Internos</h2>
        <p v-if="!internos.length" class="vazio">Nenhum orçamento interno.</p>
        <article v-for="item in internos" :key="item.id" class="cartao">
          <strong>{{ item.nome }}</strong>
          <p class="intro">{{ item.id }} · {{ item.material }} · {{ item.minutos }} min · {{ item.pesoG }} g</p>
          <p>{{ item.enviado ? "Enviado" : "Rascunho" }} · margem {{ percentual(item.margemSite) }}</p>
          <RouterLink class="linha" :to="`/admin/orcamentos/${item.id}`">Editar</RouterLink>
        </article>
        <h2>Da loja (cliente)</h2>
        <p v-if="!clientes.length" class="vazio">Nenhum orçamento de cliente.</p>
        <article v-for="item in clientes" :key="item.id" class="cartao linha-lista">
          <div>
            <strong>{{ item.titulo }}</strong>
            <p class="intro">{{ item.status }} · {{ item.valor == null ? "sem valor" : moeda(item.valor) }} · {{ data(item.criadoEm) }}</p>
            <p>{{ item.detalhes }}</p>
          </div>
          <RouterLink class="linha" to="/admin/pedidos">Responder em Pedidos</RouterLink>
        </article>
      </template>
    </template>
  </main>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { lerToken } from "../loja/sessao";
import { requisitar } from "../../shared/http";

interface Interno { id: string; nome: string; material: string; minutos: number; pesoG: number; enviado: boolean; margemSite: number }
interface Cliente { id: string; titulo: string; status: string; valor: number | null; criadoEm: string; detalhes: string }

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const criando = ref(false);
const semAcesso = ref(false);
const erro = ref("");
const internos = ref<Interno[]>([]);
const clientes = ref<Cliente[]>([]);

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function percentual(valor: number) {
  return `${new Intl.NumberFormat("pt-BR", { maximumFractionDigits: 2 }).format(Math.round(valor * 10000) / 100)}%`;
}

function data(iso: string) {
  const dia = new Date(`${iso}T00:00:00`);
  return Number.isNaN(dia.getTime()) ? iso : dia.toLocaleDateString("pt-BR");
}

async function carregar() {
  erro.value = "";
  semAcesso.value = false;
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/admin/orcamentos", { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (resposta.status === 403) {
      semAcesso.value = true;
      return;
    }
    if (!resposta.ok) throw new Error("lista");
    const corpo = (await resposta.json()) as { internos?: Interno[]; clientes?: Cliente[] };
    internos.value = corpo.internos ?? [];
    clientes.value = corpo.clientes ?? [];
  } catch {
    erro.value = "Não foi possível carregar os orçamentos.";
  } finally {
    carregando.value = false;
  }
}

async function criar() {
  criando.value = true;
  erro.value = "";
  try {
    const resposta = await requisitar("/api/admin/orcamentos", {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) throw new Error("criar");
    const corpo = (await resposta.json()) as { id?: string };
    if (!corpo.id) throw new Error("criar");
    await router.push(`/admin/orcamentos/${corpo.id}`);
  } catch {
    erro.value = "Não foi possível criar o orçamento.";
  } finally {
    criando.value = false;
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
.cabeca, .linha-lista { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; justify-content: space-between; }
.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1, h2 { margin: 0.15rem 0 0; }
h2 { margin-top: 1.5rem; }
.intro { color: #5c6b7a; }
.cartao, .vazio { display: grid; gap: 0.45rem; margin: 0.75rem 0; padding: 1rem; border-radius: 18px; background: #fff; }
.botao, .linha { display: inline-flex; align-items: center; min-height: 44px; border: 0; border-radius: 999px; padding: 0 1rem; font: inherit; font-weight: 800; cursor: pointer; text-decoration: none; }
.botao { background: #e8772a; color: #fff; }
.linha { background: transparent; color: #0f6e6e; }
.aviso { color: #9b2c2c; }
button:disabled { opacity: 0.7; }
</style>
