<template>
  <div class="miolo">
    <EstadoVazio v-if="!token" titulo="Entre para ver o recibo">
      <RouterLink class="botao" :to="{ path: '/conta/entrar', query: { returnUrl: `/recibo/${id}` } }">Entrar</RouterLink>
    </EstadoVazio>
    <p v-else-if="carregando" role="status">Carregando o recibo...</p>
    <AvisoErro v-else-if="erroRede" :texto="erroRede" @tentar="carregar" />
    <EstadoVazio v-else-if="naoEncontrado" titulo="Recibo não encontrado" texto="Confira o endereço ou abra o recibo pela lista de pedidos.">
      <RouterLink class="botao" to="/conta/pedidos">Meus pedidos</RouterLink>
    </EstadoVazio>

    <template v-else-if="recibo">
      <div class="sucesso no-print">
        <img src="/loja/mascote.webp" alt="" width="130" height="110" />
        <div>
          <h1>{{ novo ? "Pedido registrado!" : "Seu recibo" }}</h1>
          <p class="discreto">{{ novo ? "Obrigado pela compra. Acompanhe cada etapa em Meus pedidos." : "Imprima ou volte para os seus pedidos." }}</p>
          <div class="acoes">
            <RouterLink class="botao" to="/conta/pedidos">Ver meus pedidos</RouterLink>
            <button class="botao-linha" type="button" @click="imprimir"><Printer :size="20" aria-hidden="true" />Imprimir</button>
          </div>
        </div>
      </div>

      <article class="cartao folha">
        <header>
          <img :src="logo" alt="Cria Lab DM" />
          <div>
            <h2>Recibo</h2>
            <p class="discreto">{{ recibo.id }}<br />{{ dataHora(recibo.criadoEm) }}</p>
          </div>
        </header>
        <ul>
          <li v-for="(item, indice) in recibo.itens" :key="`${item.titulo}-${indice}`">
            <span>
              <strong>{{ item.quantidade }}x {{ item.titulo }}</strong>
              <small v-if="item.detalhes || variacao(item)">{{ item.detalhes || variacao(item) }}</small>
            </span>
            <span>{{ moeda(item.totalLinha) }}</span>
          </li>
        </ul>
        <dl>
          <div v-if="recibo.descontoCupom > 0"><dt>Cupom</dt><dd>− {{ moeda(recibo.descontoCupom) }}</dd></div>
          <div v-if="recibo.descontoAVista > 0"><dt>Desconto à vista</dt><dd>− {{ moeda(recibo.descontoAVista) }}</dd></div>
          <div><dt>Frete ({{ recibo.freteNome }})</dt><dd>{{ recibo.freteCobrado === 0 ? "Grátis" : moeda(recibo.freteCobrado) }}</dd></div>
          <div class="total"><dt>Total</dt><dd>{{ moeda(recibo.total) }}</dd></div>
        </dl>
        <dl class="entrega">
          <div><dt>Entrega</dt><dd>{{ recibo.endereco }}<br />CEP {{ mascaraCep(recibo.cep) }}</dd></div>
          <div><dt>Pagamento</dt><dd>{{ formaPagamento(recibo.forma) }}</dd></div>
          <div><dt>Nota fiscal</dt><dd>Pendente de transmissão</dd></div>
        </dl>
        <footer class="discreto">{{ recibo.nomeLoja }} · CNPJ {{ recibo.cnpj }}</footer>
      </article>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import { Printer } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import EstadoVazio from "./EstadoVazio.vue";
import { moeda } from "./home";
import { lerToken } from "./favoritos";
import { formaPagamento } from "./pedidos";
import { mascaraCep } from "../../shared/formato";
import { requisitar } from "../../shared/http";

interface ItemRecibo {
  titulo: string;
  corEscolhida: string | null;
  tamanhoEscolhido: string | null;
  detalhes: string;
  quantidade: number;
  precoUnitario: number;
  totalLinha: number;
}

interface Recibo {
  id: string;
  criadoEm: string;
  endereco: string;
  cep: string;
  forma: string;
  freteNome: string;
  descontoCupom: number;
  descontoAVista: number;
  freteCobrado: number;
  total: number;
  nomeLoja: string;
  cnpj: string;
  itens: ItemRecibo[];
}

const logo = "/marca/logo-preta.svg";
const route = useRoute();
const id = computed(() => String(route.params.id ?? ""));
const novo = computed(() => route.query.novo === "1");
const token = ref(lerToken());
const carregando = ref(false);
const erroRede = ref("");
const naoEncontrado = ref(false);
const recibo = ref<Recibo | null>(null);

function variacao(item: ItemRecibo) {
  return [item.corEscolhida, item.tamanhoEscolhido].filter((parte) => parte && parte.trim()).join(" ");
}

function dataHora(iso: string) {
  const data = new Date(iso);
  if (Number.isNaN(data.getTime())) return iso;
  return data
    .toLocaleString("pt-BR", {
      day: "2-digit",
      month: "2-digit",
      year: "numeric",
      hour: "2-digit",
      minute: "2-digit",
      hour12: false,
    })
    .replace(",", "");
}

function imprimir() {
  window.print();
}

async function carregar() {
  erroRede.value = "";
  naoEncontrado.value = false;
  recibo.value = null;
  token.value = lerToken();
  if (!token.value || !id.value) return;
  carregando.value = true;
  try {
    const resposta = await requisitar(`/api/loja/pedidos/${encodeURIComponent(id.value)}`, {
      headers: { Authorization: `Bearer ${token.value}` },
    });
    if (resposta.status === 401) {
      token.value = null;
      return;
    }
    if (resposta.status === 404) {
      naoEncontrado.value = true;
      return;
    }
    if (!resposta.ok) throw new Error("recibo");
    recibo.value = (await resposta.json()) as Recibo;
  } catch {
    erroRede.value = "Não foi possível carregar o recibo.";
  } finally {
    carregando.value = false;
  }
}

watch(id, () => void carregar(), { immediate: true });
</script>

<style scoped>
.miolo {
  max-width: 760px;
}

.sucesso {
  display: flex;
  flex-wrap: wrap;
  gap: 1.5rem;
  align-items: center;
  margin-bottom: 2rem;
}

.acoes {
  display: flex;
  flex-wrap: wrap;
  gap: 0.6rem;
  margin-top: 1rem;
}

.folha,
ul,
dl {
  display: grid;
  gap: 1.25rem;
}

header {
  display: flex;
  gap: 1rem;
  align-items: center;
  justify-content: space-between;
}

header div {
  text-align: right;
}

header img {
  height: 56px;
}

ul,
dl {
  gap: 0.6rem;
  margin: 0;
  padding: 1.1rem 0 0;
  border-top: 1px solid var(--linha);
  list-style: none;
}

li,
dl div {
  display: flex;
  gap: 1.5rem;
  justify-content: space-between;
}

small {
  display: block;
  color: var(--tinta-suave);
  font-size: 0.9rem;
}

dt {
  color: var(--tinta-suave);
}

dd {
  margin: 0;
  text-align: right;
}

.total,
.total dt {
  color: var(--tinta);
  font-family: var(--fonte-titulo);
  font-size: 1.4rem;
  font-weight: 700;
}

.folha footer {
  font-size: 0.9rem;
}
</style>
