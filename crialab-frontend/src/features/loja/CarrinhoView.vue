<template>
  <div class="miolo">
    <header class="cabeca-pagina"><h1>Carrinho</h1></header>

    <EstadoVazio v-if="!carrinho.itens.length" titulo="Seu carrinho está vazio" texto="Escolha uma peça pronta ou peça uma do seu jeito.">
      <RouterLink class="botao" to="/produtos">Ver as peças</RouterLink>
    </EstadoVazio>

    <div v-else class="colunas">
      <div>
        <AvisoErro v-if="erro" :texto="erro" @tentar="atualizar" />
        <ul class="itens">
          <li v-for="(item, indice) in linhas" :key="chave(item, indice)">
            <RouterLink class="foto" :to="`/produto/${item.produtoId}`" tabindex="-1" aria-hidden="true"><img :src="caminhoMidia(item.foto)" alt="" width="112" height="112" /></RouterLink>
            <div class="dados">
              <RouterLink class="nome" :to="`/produto/${item.produtoId}`">{{ item.titulo }}</RouterLink>
              <span v-if="item.detalhes" class="discreto">{{ item.detalhes }}</span>
              <span class="discreto">{{ moeda(item.precoUnitario) }} cada</span>
            </div>
            <strong class="valor">{{ moeda(item.totalLinha) }}</strong>
            <div class="controles">
              <SeletorQuantidade :model-value="item.quantidade" :maximo="QUANTIDADE_MAXIMA" @update:model-value="mudarQuantidade(indice, $event)" />
              <button class="botao-texto" type="button" :aria-label="`Remover ${item.titulo}`" @click="remover(indice)"><Trash2 :size="18" aria-hidden="true" />Remover</button>
            </div>
          </li>
        </ul>
        <RouterLink class="botao-texto" to="/produtos"><ArrowLeft :size="18" aria-hidden="true" />Continuar comprando</RouterLink>
      </div>

      <aside class="cartao resumo">
        <h2>Resumo</h2>
        <p class="subtotal"><span>Subtotal</span><strong aria-live="polite">{{ moeda(subtotal) }}</strong></p>
        <p class="discreto">Frete, cupom e desconto do Pix entram na próxima etapa.</p>
        <RouterLink class="botao" to="/checkout">Finalizar pedido</RouterLink>
      </aside>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { RouterLink } from "vue-router";
import { ArrowLeft, Trash2 } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import EstadoVazio from "./EstadoVazio.vue";
import SeletorQuantidade from "./SeletorQuantidade.vue";
import { caminhoMidia, moeda } from "./home";
import { useCarrinho, type ItemCarrinho } from "./carrinho";
import { requisitar } from "../../shared/http";

interface LinhaVista extends ItemCarrinho {
  totalLinha: number;
}

const QUANTIDADE_MAXIMA = 999;
const carrinho = useCarrinho();
const erro = ref("");
const subtotalServidor = ref<number | null>(null);
let consulta = 0;

const linhas = computed<LinhaVista[]>(() =>
  carrinho.itens.map((item) => ({
    ...item,
    totalLinha: item.precoUnitario * item.quantidade,
  })),
);

const subtotal = computed(() => subtotalServidor.value ?? carrinho.subtotal());

function chave(item: LinhaVista, indice: number) {
  return `${item.produtoId}|${item.cor ?? ""}|${item.tamanho ?? ""}|${item.detalhes ?? ""}|${indice}`;
}

async function atualizar() {
  erro.value = "";
  subtotalServidor.value = null;
  const atual = ++consulta;
  if (!carrinho.itens.length) return;
  try {
    const resposta = await requisitar("/api/loja/carrinho/resumo", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ itens: carrinho.itens, total: 0 }),
    });
    if (!resposta.ok) throw new Error("resumo");
    const corpo = (await resposta.json()) as { subtotal: number };
    if (atual === consulta) subtotalServidor.value = corpo.subtotal;
  } catch {
    if (atual === consulta) erro.value = "Não foi possível atualizar o carrinho.";
  }
}

function mudarQuantidade(indice: number, quantidade: number) {
  carrinho.mudarQuantidade(indice, quantidade);
  void atualizar();
}

function remover(indice: number) {
  carrinho.remover(indice);
  void atualizar();
}

void atualizar();
</script>

<style scoped>
.colunas {
  display: grid;
  gap: 2rem;
}

.itens {
  margin: 0 0 1rem;
  padding: 0;
  border-top: 1px solid var(--linha);
  list-style: none;
}

.itens li {
  display: grid;
  grid-template-columns: 88px 1fr auto;
  gap: 0.75rem 1rem;
  padding: 1.25rem 0;
  border-bottom: 1px solid var(--linha);
}

.foto {
  grid-row: span 2;
}

.foto img {
  display: block;
  width: 88px;
  height: 88px;
  border-radius: 10px;
  background: var(--fundo-suave);
  object-fit: cover;
}

.dados {
  display: grid;
  align-content: start;
  min-width: 0;
}

.nome {
  color: var(--tinta);
  font-weight: 650;
  text-decoration: none;
}

.nome:hover {
  text-decoration: underline;
}

.dados .discreto {
  font-size: 0.925rem;
}

.valor {
  font-size: 1.1rem;
}

.controles {
  display: flex;
  flex-wrap: wrap;
  grid-column: 2 / -1;
  gap: 0.5rem;
  align-items: center;
  justify-content: space-between;
}

.resumo {
  display: grid;
  gap: 1rem;
}

.subtotal {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
}

.subtotal strong {
  font-family: var(--fonte-titulo);
  font-size: 1.6rem;
}

@media (min-width: 900px) {
  .colunas {
    grid-template-columns: minmax(0, 1fr) 340px;
    gap: 3.5rem;
    align-items: start;
  }

  .itens li {
    grid-template-columns: 112px 1fr auto;
  }

  .foto img {
    width: 112px;
    height: 112px;
  }

  .resumo {
    position: sticky;
    top: 100px;
  }
}
</style>
