<template>
  <div class="miolo">
    <header class="cabeca-pagina">
      <h1>{{ dados?.titulo ?? "Produtos" }}</h1>
      <p v-if="dados" class="discreto">{{ dados.texto }}</p>
    </header>

    <nav class="modalidades" aria-label="Modalidades">
      <RouterLink v-for="item in MODALIDADES" :key="item.id" :to="{ path: '/produtos', query: item.id ? { ModalidadeFiltro: item.id } : {} }" custom v-slot="{ href, navigate }">
        <a :href="href" :aria-current="modalidade === item.id ? 'page' : undefined" @click="navigate">{{ item.nome }}</a>
      </RouterLink>
    </nav>

    <GradeCarregando v-if="carregando" />
    <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />
    <EstadoVazio v-else-if="!pecas.length" titulo="Nenhuma peça por aqui ainda" texto="Veja as outras modalidades ou peça a sua sob medida.">
      <RouterLink class="botao" to="/produtos">Ver todas as peças</RouterLink>
    </EstadoVazio>
    <template v-else>
      <div class="barra">
        <p class="discreto" role="status">{{ pecas.length }} {{ pecas.length === 1 ? "peça" : "peças" }}</p>
        <label>
          Ordenar por
          <select v-model="ordem">
            <option value="nome">Nome</option>
            <option value="menor">Menor preço</option>
            <option value="maior">Maior preço</option>
          </select>
        </label>
      </div>
      <div class="grade-pecas">
        <CartaoProduto v-for="p in pecas" :key="p.id" :peca="p" />
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import AvisoErro from "./AvisoErro.vue";
import CartaoProduto from "./CartaoProduto.vue";
import EstadoVazio from "./EstadoVazio.vue";
import GradeCarregando from "./GradeCarregando.vue";
import { obterJson } from "../../shared/http";

interface ProdutoLista {
  id: string;
  titulo: string;
  preco: number;
  modalidadeId: string;
  modalidadeNome: string;
  categoriaNome: string;
  foto: string | null;
  prazoTipo: string;
  freteGratis: boolean;
  prazoDias: number;
  prazoInicio: string | null;
  prazoFim: string | null;
}

interface ListaDados {
  titulo: string;
  resumo: string | null;
  texto: string;
  freteGratisAPartir: number;
  produtos: ProdutoLista[];
}

type Ordem = "nome" | "menor" | "maior";

const MODALIDADES = [
  { id: "", nome: "Todas" },
  { id: "pronta-entrega", nome: "Pronta Entrega" },
  { id: "sob-demanda", nome: "Sob Demanda" },
  { id: "personalizado", nome: "Personalizados" },
];
const COMPARAR: Record<Ordem, (a: ProdutoLista, b: ProdutoLista) => number> = {
  nome: (a, b) => a.titulo.localeCompare(b.titulo, "pt-BR"),
  menor: (a, b) => a.preco - b.preco,
  maior: (a, b) => b.preco - a.preco,
};
const route = useRoute();
const ordem = ref<Ordem>("nome");
const dados = ref<ListaDados | null>(null);
const carregando = ref(true);
const erro = ref("");
const modalidade = computed(() => {
  const filtro = route.query.ModalidadeFiltro;
  return typeof filtro === "string" ? filtro : "";
});
const pecas = computed(() => [...(dados.value?.produtos ?? [])].sort(COMPARAR[ordem.value]));

async function carregar() {
  carregando.value = true;
  erro.value = "";
  try {
    const params = new URLSearchParams();
    if (modalidade.value.trim()) params.set("modalidadeFiltro", modalidade.value);
    dados.value = await obterJson<ListaDados>(`/api/loja/produtos?${params.toString()}`);
  } catch {
    dados.value = null;
    erro.value = "Não foi possível carregar a lista.";
  } finally {
    carregando.value = false;
  }
}

watch(() => route.query.ModalidadeFiltro, () => void carregar());
onMounted(carregar);
</script>

<style scoped>
.cabeca-pagina {
  margin-bottom: 1.25rem;
}

.modalidades {
  display: flex;
  gap: 0.5rem;
  margin: 0 -1rem;
  padding: 0 1rem;
  overflow-x: auto;
  scrollbar-width: none;
}

.modalidades a {
  display: inline-flex;
  flex: none;
  align-items: center;
  min-height: 44px;
  padding: 0 1rem;
  border: 1px solid var(--linha);
  border-radius: 999px;
  color: var(--tinta);
  font-weight: 550;
  text-decoration: none;
}

.modalidades a:hover {
  border-color: var(--tinta);
}

.modalidades a[aria-current] {
  border-color: var(--tinta);
  background: var(--tinta);
  color: #fff;
}

.modalidades + * {
  margin-top: 1.5rem;
}

.barra {
  display: flex;
  gap: 1rem;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 1.25rem;
}

.barra label {
  display: flex;
  gap: 0.6rem;
  align-items: center;
  font-weight: 550;
  white-space: nowrap;
}

.barra select {
  width: auto;
  min-height: 44px;
}
</style>
