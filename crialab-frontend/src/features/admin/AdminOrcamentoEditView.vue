<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Administração</p>
          <h1>{{ form.nome || "Editar orçamento" }}</h1>
          <p class="intro">Custo, prazo e preços por canal.</p>
        </div>
        <RouterLink class="linha" to="/admin/orcamentos">Voltar</RouterLink>
      </header>
      <p v-if="carregando">Carregando o orçamento...</p>
      <p v-else-if="semAcesso" class="aviso" role="alert">Você não tem acesso a esta área.</p>
      <p v-else-if="naoEncontrado" class="aviso" role="alert">Orçamento não encontrado.</p>
      <p v-else-if="erro && !form.id" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <form v-else class="cartao" @submit.prevent="salvar" @input="agendar">
        <p v-if="ok" role="status">{{ ok }}</p>
        <p v-if="erro" class="aviso" role="alert">{{ erro }}</p>
        <div class="grade">
          <label>Nome<input v-model="form.nome" required></label>
          <label>Material<input v-model="form.material"></label>
          <label>Minutos<input v-model.number="form.minutos" type="number" min="0"></label>
          <label>Peso (g)<input v-model.number="form.pesoG" type="number" step="0.01" min="0"></label>
          <label>Lixo (g)<input v-model.number="form.lixoG" type="number" step="0.01" min="0"></label>
          <label>Preço kg (R$)<input v-model.number="form.precoKg" type="number" step="0.01" min="0"></label>
          <label>Energia / min<input v-model.number="form.energiaPorMinuto" type="number" step="0.0001" min="0"></label>
          <label>Depreciação / min<input v-model.number="form.depreciacao" type="number" step="0.0001" min="0"></label>
          <label>Manutenção / min<input v-model.number="form.manutencao" type="number" step="0.0001" min="0"></label>
          <label>Serviço<input v-model.number="form.servico" type="number" step="0.01" min="0"></label>
          <label>Taxa falha (0–1)<input v-model.number="form.taxaFalha" type="number" step="0.01" min="0" max="1"></label>
          <label>Margem site (0–1)<input v-model.number="form.margemSite" type="number" step="0.01" min="0" max="0.99"></label>
          <label>Desconto (%)<input v-model.number="form.descontoPct" type="number" step="0.5" min="0" max="90"></label>
          <label>Frete canal (R$)<input v-model.number="form.freteCanal" type="number" step="0.01" min="0"></label>
          <label class="check"><input v-model="form.enviado" type="checkbox"> Enviado ao cliente</label>
        </div>
        <section>
          <div class="cabeca">
            <div>
              <h2>Itens extras</h2>
              <p class="intro">Embalagem, pintura, frete interno…</p>
            </div>
            <button class="linha" type="button" @click="adicionar">+ Item</button>
          </div>
          <p v-if="!form.itens.length" class="intro">Nenhum item extra.</p>
          <article v-for="(item, indice) in form.itens" :key="indice" class="item">
            <label>Nome<input v-model="item.nome"></label>
            <label>Qtd<input v-model.number="item.quantidade" type="number" step="0.01"></label>
            <label>Preço<input v-model.number="item.preco" type="number" step="0.01"></label>
            <button class="linha" type="button" @click="form.itens.splice(indice, 1)">Remover</button>
          </article>
        </section>
        <div class="canais">
          <article>
            <h2>Conta</h2>
            <p>Filamento {{ moeda(calculo.conta.filamento) }}</p>
            <p>Tempo {{ moeda(calculo.conta.tempo) }}</p>
            <p>Parâmetros {{ moeda(calculo.conta.parametros) }}</p>
            <p>Custo {{ moeda(calculo.conta.custo) }}</p>
            <p>Lucro {{ moeda(calculo.conta.lucro) }} · Reserva {{ moeda(calculo.conta.reserva) }}</p>
            <p>Prazo ~ {{ calculo.conta.horas }} h / {{ calculo.conta.dias }} d</p>
          </article>
          <article>
            <h2>Site</h2>
            <p class="preco">{{ moeda(calculo.conta.precoSite) }}</p>
            <p class="intro">À vista na loja (arredondado para cima).</p>
          </article>
          <article>
            <h2>Shopee</h2>
            <p v-if="calculo.shopee.faixasVazias" class="intro">Sem faixas de marketplace no seed.</p>
            <p v-else-if="calculo.shopee.preco == null" class="intro">{{ calculo.shopee.aviso || "Sem preço válido." }}</p>
            <template v-else>
              <p class="preco">{{ moeda(calculo.shopee.preco) }}</p>
              <p class="intro">Líquido {{ moeda(calculo.shopee.liquido || 0) }} · comissão {{ moeda(calculo.shopee.comissao) }}</p>
              <p v-if="calculo.shopee.aviso" class="aviso">{{ calculo.shopee.aviso }}</p>
            </template>
          </article>
        </div>
        <div class="acoes">
          <button class="botao" type="submit" :disabled="salvando">Salvar</button>
          <RouterLink class="linha" to="/admin/orcamentos">Cancelar</RouterLink>
        </div>
      </form>
    </template>
  </main>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { lerToken } from "../loja/sessao";
import { requisitar } from "../../shared/http";

interface Item { nome: string; quantidade: number; preco: number }
interface Conta { filamento: number; tempo: number; parametros: number; custo: number; lucro: number; reserva: number; horas: number; dias: number; precoSite: number }
interface Shopee { faixasVazias: boolean; preco: number | null; liquido: number | null; comissao: number; aviso: string }
interface Calculo { conta: Conta; shopee: Shopee }
interface Edicao {
  id: string; nome: string; material: string; minutos: number; pesoG: number; lixoG: number; precoKg: number;
  energiaPorMinuto: number; depreciacao: number; manutencao: number; servico: number; taxaFalha: number;
  margemSite: number; descontoPct: number; freteCanal: number; enviado: boolean; itens: Item[];
  calculo?: Calculo;
}

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const salvando = ref(false);
const semAcesso = ref(false);
const naoEncontrado = ref(false);
const erro = ref("");
const ok = ref("");
const form = reactive<Edicao>(vazio());
const calculo = ref<Calculo>(calculoVazio());
let pedidoCalculo = 0;
let timerCalculo = 0;

function calculoVazio(): Calculo {
  return {
    conta: { filamento: 0, tempo: 0, parametros: 0, custo: 0, lucro: 0, reserva: 0, horas: 0, dias: 0, precoSite: 0 },
    shopee: { faixasVazias: false, preco: null, liquido: null, comissao: 0, aviso: "" },
  };
}

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function vazio(): Edicao {
  return {
    id: "", nome: "", material: "", minutos: 0, pesoG: 0, lixoG: 0, precoKg: 0, energiaPorMinuto: 0,
    depreciacao: 0, manutencao: 0, servico: 0, taxaFalha: 0, margemSite: 0, descontoPct: 0, freteCanal: 0,
    enviado: false, itens: [],
  };
}

function aplicar(corpo: Edicao) {
  Object.assign(form, corpo, { itens: (corpo.itens ?? []).map(item => ({ ...item })) });
  if (corpo.calculo) calculo.value = corpo.calculo;
}

function corpoCalculo() {
  return {
    nome: form.nome,
    material: form.material,
    minutos: form.minutos,
    pesoG: form.pesoG,
    lixoG: form.lixoG,
    precoKg: form.precoKg,
    energiaPorMinuto: form.energiaPorMinuto,
    depreciacao: form.depreciacao,
    manutencao: form.manutencao,
    servico: form.servico,
    taxaFalha: form.taxaFalha,
    margemSite: form.margemSite,
    descontoPct: form.descontoPct,
    freteCanal: form.freteCanal,
    enviado: form.enviado,
    itens: form.itens,
  };
}

function agendar() {
  window.clearTimeout(timerCalculo);
  timerCalculo = window.setTimeout(() => { void calcular(); }, 250);
}

async function calcular() {
  const atual = ++pedidoCalculo;
  try {
    const resposta = await requisitar("/api/admin/orcamentos/calcular", {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}`, "Content-Type": "application/json" },
      body: JSON.stringify(corpoCalculo()),
    });
    if (!resposta.ok || atual !== pedidoCalculo) return;
    calculo.value = (await resposta.json()) as Calculo;
  } catch {
    if (atual === pedidoCalculo) erro.value = "Não foi possível calcular o preço.";
  }
}

function adicionar() {
  form.itens.push({ nome: "Item", quantidade: 1, preco: 0 });
}

async function carregar() {
  erro.value = "";
  ok.value = "";
  semAcesso.value = false;
  naoEncontrado.value = false;
  carregando.value = true;
  try {
    const resposta = await requisitar(`/api/admin/orcamentos/${rota.params.id}`, {
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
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
    if (!resposta.ok) throw new Error("carregar");
    aplicar((await resposta.json()) as Edicao);
  } catch {
    erro.value = "Não foi possível carregar o orçamento.";
  } finally {
    carregando.value = false;
  }
}

async function salvar() {
  if (!form.nome.trim()) {
    erro.value = "Informe o nome.";
    ok.value = "";
    return;
  }
  salvando.value = true;
  erro.value = "";
  ok.value = "";
  try {
    const resposta = await requisitar(`/api/admin/orcamentos/${form.id}`, {
      method: "PUT",
      headers: { Authorization: `Bearer ${lerToken()}`, "Content-Type": "application/json" },
      body: JSON.stringify(corpoCalculo()),
    });
    if (resposta.status === 400) {
      const corpo = (await resposta.json()) as { erros?: string[] };
      erro.value = corpo.erros?.[0] || "Informe o nome.";
      return;
    }
    if (!resposta.ok) throw new Error("salvar");
    await carregar();
    ok.value = "Orçamento salvo.";
  } catch {
    erro.value = "Não foi possível salvar o orçamento.";
  } finally {
    salvando.value = false;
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
.cabeca, .acoes, .item { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: end; }
.cabeca { align-items: center; justify-content: space-between; }
.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1, h2 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }
.cartao { display: grid; gap: 0.9rem; margin: 0.75rem 0; padding: 1rem; border-radius: 18px; background: #fff; }
.grade, .canais { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 0.75rem; }
.canais article { display: grid; gap: 0.25rem; padding: 0.85rem; border-radius: 16px; background: #f6f8fb; }
.preco { margin: 0; font-size: 1.6rem; font-weight: 800; }
label { display: grid; gap: 0.3rem; font-weight: 700; }
input { min-height: 44px; border: 1px solid #d5dde6; border-radius: 12px; padding: 0 0.75rem; font: inherit; }
.check { display: flex; align-items: center; gap: 0.5rem; }
.check input { width: auto; min-height: auto; }
.botao, .linha { display: inline-flex; align-items: center; min-height: 44px; border: 0; border-radius: 999px; padding: 0 1rem; font: inherit; font-weight: 800; cursor: pointer; text-decoration: none; }
.botao { background: #e8772a; color: #fff; }
.linha { background: transparent; color: #0f6e6e; }
.aviso { color: #9b2c2c; }
button:disabled { opacity: 0.7; }
</style>
