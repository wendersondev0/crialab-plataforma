<template>
  <div class="miolo">
    <header class="cabeca-pagina">
      <h1>{{ termoAplicado ? `Resultados para “${termoAplicado}”` : "Buscar peças" }}</h1>
      <p v-if="dados" class="discreto" role="status">{{ dados.resumo }}</p>
    </header>

    <GradeCarregando v-if="carregando && !dados" texto="Carregando a busca..." />
    <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />

    <div v-else-if="dados" class="colunas">
      <form autocomplete="off" @submit.prevent="aplicar">
        <button class="botao-linha abrir-filtros" type="button" :aria-expanded="filtrosAbertos" aria-controls="filtros" @click="filtrosAbertos = !filtrosAbertos">
          <SlidersHorizontal :size="20" aria-hidden="true" />{{ filtrosAbertos ? "Fechar filtros" : "Filtrar e ordenar" }}
        </button>
        <div id="filtros" class="filtros" :class="{ abertos: filtrosAbertos }">
          <div ref="caixa" class="caixa">
            <label class="campo">
              Texto
              <input
                v-model="termo"
                type="search"
                placeholder="Nome, material ou tema"
                autocomplete="off"
                role="combobox"
                aria-autocomplete="list"
                :aria-expanded="sugestoes.length > 0"
                aria-controls="sugestoes"
                @input="agendarSugestoes"
                @keydown.esc="fecharSugestoes"
              />
            </label>
            <div v-if="sugestoes.length" id="sugestoes" class="sugestoes">
              <RouterLink v-for="s in sugestoes" :key="s.id" :to="`/produto/${s.id}`" @click="fecharSugestoes">
                <img :src="caminhoMidia(s.foto)" alt="" width="48" height="48" />
                <span>
                  <strong>{{ s.titulo }}</strong>
                  <span class="discreto">{{ moeda(s.preco) }}<template v-if="s.categoria"> · {{ s.categoria }}</template></span>
                </span>
              </RouterLink>
            </div>
          </div>
          <label class="campo">Ordenar por
            <select v-model="ordem" @change="aplicar">
              <option value="relevancia">Relevância</option>
              <option value="preco">Menor preço</option>
              <option value="preco-desc">Maior preço</option>
              <option value="vendas">Mais vendidos</option>
              <option value="novidade">Novidades</option>
            </select>
          </label>
          <label class="campo">Tema
            <select v-model="categoria" @change="aplicar">
              <option value="">Todos</option>
              <option v-for="c in dados.categorias" :key="c.id" :value="c.id">{{ c.nome }}</option>
            </select>
          </label>
          <fieldset>
            <legend>Preço</legend>
            <label><span class="so-leitor">Preço mínimo</span><input v-model="precoMin" type="text" inputmode="decimal" placeholder="De R$" /></label>
            <label><span class="so-leitor">Preço máximo</span><input v-model="precoMax" type="text" inputmode="decimal" placeholder="Até R$" /></label>
          </fieldset>
          <label class="campo">Avaliação
            <select v-model="nota" @change="aplicar">
              <option value="">Qualquer nota</option>
              <option value="4">4 estrelas ou mais</option>
              <option value="5">5 estrelas</option>
            </select>
          </label>
          <div>
            <label class="marcar"><input v-model="freteGratis" type="checkbox" @change="aplicar" /> Frete grátis</label>
            <label class="marcar"><input v-model="aVista" type="checkbox" @change="aplicar" /> Desconto à vista</label>
            <label class="marcar"><input v-model="personalizavel" type="checkbox" @change="aplicar" /> Aceita personalização</label>
          </div>
          <button class="botao" type="submit">Aplicar filtros</button>
          <p class="discreto dica">Frete grátis a partir de {{ dados.freteGratisTexto }}.</p>
        </div>
      </form>

      <div class="resultados" :class="{ atualizando: carregando }" :aria-busy="carregando">
        <p v-if="dados.mensagem" class="aviso-erro" role="status">{{ dados.mensagem }}</p>
        <div v-if="dados.ativos.length" class="ativos" aria-label="Filtros aplicados">
          <RouterLink v-for="ativo in dados.ativos" :key="ativo.rotulo" :to="sem(ativo.remover)" :aria-label="`Remover filtro ${ativo.rotulo}`">
            {{ ativo.rotulo }} <X :size="16" aria-hidden="true" />
          </RouterLink>
          <RouterLink class="limpar" to="/busca">Limpar tudo</RouterLink>
        </div>
        <EstadoVazio
          v-if="!dados.resultados.length"
          :titulo="dados.temFiltro ? 'Nenhuma peça com esses filtros' : 'A vitrine ainda não tem peças'"
          texto="Tente outra palavra ou conte a sua ideia: a oficina cria sob medida."
        >
          <RouterLink v-if="dados.temFiltro" class="botao-linha" to="/busca">Limpar filtros</RouterLink>
          <RouterLink class="botao" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'personalizado' } }">Pedir sob medida</RouterLink>
        </EstadoVazio>
        <div v-else class="grade-pecas">
          <CartaoProduto v-for="p in dados.resultados" :key="p.id" :peca="p" />
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { SlidersHorizontal, X } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import CartaoProduto from "./CartaoProduto.vue";
import EstadoVazio from "./EstadoVazio.vue";
import GradeCarregando from "./GradeCarregando.vue";
import { obterJson } from "../../shared/http";
import { caminhoMidia, moeda } from "./home";

interface Categoria {
  id: string;
  nome: string;
}

interface FiltroAtivo {
  rotulo: string;
  remover: string[];
}

interface Sugestao {
  id: string;
  titulo: string;
  preco: number;
  categoria: string;
  foto: string | null;
}

interface BuscaItem {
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

interface BuscaDados {
  ajuda: string;
  mensagem: string | null;
  temFiltro: boolean;
  resumo: string;
  freteGratisAPartir: number;
  freteGratisTexto: string;
  filtros: {
    q: string | null;
    categoria: string | null;
    precoMin: string;
    precoMax: string;
    ordem: string;
    nota: string | null;
    freteGratis: boolean;
    aVista: boolean;
    personalizavel: boolean;
  };
  categorias: Categoria[];
  ativos: FiltroAtivo[];
  resultados: BuscaItem[];
}

const route = useRoute();
const router = useRouter();
const dados = ref<BuscaDados | null>(null);
const carregando = ref(true);
const erro = ref("");
const termo = ref("");
const categoria = ref("");
const precoMin = ref("");
const precoMax = ref("");
const nota = ref("");
const ordem = ref("relevancia");
const freteGratis = ref(false);
const aVista = ref(false);
const personalizavel = ref(false);
const sugestoes = ref<Sugestao[]>([]);
const filtrosAbertos = ref(false);
const caixa = ref<HTMLElement | null>(null);
const termoAplicado = computed(() => dados.value?.filtros.q ?? "");
let timer = 0;

function queryAtual(): Record<string, string> {
  const q: Record<string, string> = {};
  for (const chave of ["q", "categoria", "precoMin", "precoMax", "ordem", "nota", "freteGratis", "aVista", "personalizavel"]) {
    const valor = route.query[chave];
    if (typeof valor === "string" && valor.trim()) q[chave] = valor;
  }
  return q;
}

function sem(chaves: string[]) {
  const q = queryAtual();
  for (const chave of chaves) delete q[chave];
  return { path: "/busca", query: q };
}

function aplicar() {
  const q: Record<string, string> = {};
  const texto = termo.value.trim();
  if (texto) q.q = texto;
  if (categoria.value) q.categoria = categoria.value;
  if (precoMin.value.trim()) q.precoMin = precoMin.value.trim();
  if (precoMax.value.trim()) q.precoMax = precoMax.value.trim();
  if (nota.value) q.nota = nota.value;
  if (ordem.value && ordem.value !== "relevancia") q.ordem = ordem.value;
  if (freteGratis.value) q.freteGratis = "1";
  if (aVista.value) q.aVista = "1";
  if (personalizavel.value) q.personalizavel = "1";
  fecharSugestoes();
  router.push({ path: "/busca", query: q });
}

function preencher(busca: BuscaDados) {
  termo.value = busca.filtros.q ?? "";
  categoria.value = busca.filtros.categoria ?? "";
  precoMin.value = busca.filtros.precoMin;
  precoMax.value = busca.filtros.precoMax;
  nota.value = busca.filtros.nota ?? "";
  ordem.value = busca.filtros.ordem || "relevancia";
  freteGratis.value = busca.filtros.freteGratis;
  aVista.value = busca.filtros.aVista;
  personalizavel.value = busca.filtros.personalizavel;
}

async function carregar() {
  carregando.value = true;
  erro.value = "";
  fecharSugestoes();
  try {
    const params = new URLSearchParams(queryAtual());
    const busca = await obterJson<BuscaDados>(`/api/loja/busca?${params.toString()}`);
    dados.value = busca;
    preencher(busca);
  } catch {
    dados.value = null;
    erro.value = "Não foi possível carregar a busca.";
  } finally {
    carregando.value = false;
  }
}

function agendarSugestoes() {
  window.clearTimeout(timer);
  const valor = termo.value.trim();
  if (valor.length < 2) {
    fecharSugestoes();
    return;
  }
  timer = window.setTimeout(() => void buscarSugestoes(valor), 220);
}

async function buscarSugestoes(valor: string) {
  const params = new URLSearchParams();
  params.set("q", valor);
  if (categoria.value) params.set("categoria", categoria.value);
  if (precoMin.value.trim()) params.set("precoMin", precoMin.value.trim());
  if (precoMax.value.trim()) params.set("precoMax", precoMax.value.trim());
  if (nota.value) params.set("nota", nota.value);
  if (freteGratis.value) params.set("freteGratis", "1");
  if (aVista.value) params.set("aVista", "1");
  if (personalizavel.value) params.set("personalizavel", "1");
  try {
    const lista = await obterJson<Sugestao[]>(`/api/loja/busca/sugestoes?${params.toString()}`);
    sugestoes.value = termo.value.trim() === valor ? lista : [];
  } catch {
    fecharSugestoes();
  }
}

function fecharSugestoes() {
  sugestoes.value = [];
}

function cliqueFora(evento: MouseEvent) {
  const alvo = evento.target;
  if (alvo instanceof Node && !caixa.value?.contains(alvo)) fecharSugestoes();
}

watch(() => route.query, () => void carregar());
onMounted(() => {
  document.addEventListener("click", cliqueFora);
  void carregar();
});
onBeforeUnmount(() => {
  document.removeEventListener("click", cliqueFora);
  window.clearTimeout(timer);
});
</script>

<style scoped>
.colunas,
.filtros,
form {
  display: grid;
  gap: 1.1rem;
}

.colunas {
  gap: 1.5rem;
}

.filtros:not(.abertos) {
  display: none;
}

.caixa {
  position: relative;
}

.sugestoes {
  position: absolute;
  z-index: 5;
  top: calc(100% + 0.35rem);
  right: 0;
  left: 0;
  display: grid;
  padding: 0.4rem;
  border: 1px solid var(--linha);
  border-radius: var(--raio);
  background: #fff;
  box-shadow: var(--sombra);
}

.sugestoes a {
  display: flex;
  gap: 0.7rem;
  align-items: center;
  padding: 0.4rem;
  border-radius: 8px;
  color: var(--tinta);
  line-height: 1.3;
  text-decoration: none;
}

.sugestoes a:hover {
  background: var(--fundo-suave);
}

.sugestoes img {
  flex: none;
  object-fit: cover;
  border-radius: 8px;
}

.sugestoes strong {
  display: block;
  font-weight: 600;
}

fieldset {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 0.5rem;
  margin: 0;
  padding: 0;
  border: 0;
}

legend {
  margin-bottom: 0.35rem;
  padding: 0;
  font-weight: 600;
}

.dica {
  font-size: 0.9rem;
}

.resultados {
  min-width: 0;
  transition: opacity 0.2s;
}

.atualizando {
  opacity: 0.5;
}

.ativos {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  margin-bottom: 1.25rem;
}

.ativos a {
  display: inline-flex;
  gap: 0.4rem;
  align-items: center;
  min-height: 44px;
  padding: 0 0.9rem;
  border-radius: 999px;
  background: var(--laranja-claro);
  color: #8a3606;
  font-weight: 600;
  text-decoration: none;
}

.ativos .limpar {
  background: transparent;
  color: var(--verde);
}

@media (min-width: 900px) {
  .colunas {
    grid-template-columns: 250px minmax(0, 1fr);
    gap: 2.5rem;
    align-items: start;
  }

  .abrir-filtros {
    display: none;
  }

  .filtros:not(.abertos) {
    display: grid;
  }

  .resultados .grade-pecas {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}
</style>
