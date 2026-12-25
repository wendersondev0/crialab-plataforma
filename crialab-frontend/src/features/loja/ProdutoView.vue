<template>
  <div class="miolo">
    <p v-if="carregando" class="carregando" role="status">Carregando a peça...</p>
    <EstadoVazio v-else-if="naoEncontrado" titulo="Não encontramos essa peça" texto="Ela pode ter saído da vitrine. Veja o que está disponível agora.">
      <RouterLink class="botao" to="/produtos">Ver as peças</RouterLink>
    </EstadoVazio>
    <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />

    <template v-else-if="dados">
      <nav class="trilha" aria-label="Você está em">
        <RouterLink to="/">Início</RouterLink>
        <ChevronRight :size="16" aria-hidden="true" />
        <RouterLink :to="{ path: '/produtos', query: { ModalidadeFiltro: dados.modalidadeId } }">{{ dados.modalidadeNome || dados.modalidadeId }}</RouterLink>
        <ChevronRight :size="16" aria-hidden="true" />
        <span aria-current="page">{{ dados.titulo }}</span>
      </nav>

      <div class="ficha">
        <div class="galeria">
          <button class="principal" type="button" aria-label="Ampliar a foto" @click="zoom = true">
            <img :src="caminhoMidia(fotoAtual?.arquivo)" :alt="fotoAtual?.legenda || dados.titulo" />
            <span class="lupa"><ZoomIn :size="20" aria-hidden="true" /></span>
          </button>
          <div v-if="dados.fotos.length > 1" class="miniaturas">
            <button
              v-for="(foto, indice) in dados.fotos"
              :key="foto.id"
              type="button"
              :aria-label="`Ver foto ${indice + 1}`"
              :aria-pressed="foto.id === fotoAtual?.id"
              @click="fotoId = foto.id"
            >
              <img :src="caminhoMidia(foto.arquivo)" alt="" />
            </button>
          </div>
        </div>

        <div class="info">
          <div class="titulo">
            <h1>{{ dados.titulo }}</h1>
            <button class="favorito" type="button" :aria-label="favorito ? 'Remover dos favoritos' : 'Salvar nos favoritos'" :title="favorito ? 'Remover dos favoritos' : 'Salvar nos favoritos'" :aria-pressed="favorito" :disabled="enviandoFavorito" @click="alternarFavorito">
              <Heart :size="24" :fill="favorito ? 'currentColor' : 'none'" aria-hidden="true" />
            </button>
          </div>
          <p v-if="erroFavorito" class="erro-campo" role="alert">{{ erroFavorito }}</p>
          <a v-if="dados.avaliacoes.length" class="nota" href="#avaliacoes">
            <EstrelasNota :nota="notaMedia" /> {{ numero(notaMedia) }} ({{ dados.avaliacoes.length }} {{ dados.avaliacoes.length === 1 ? "avaliação" : "avaliações" }})
          </a>

          <div class="valores">
            <s v-if="dados.precoComparativo > dados.preco">{{ moeda(dados.precoComparativo) }}</s>
            <p class="preco">{{ moeda(dados.preco) }} <span v-if="dados.oferta && dados.precoComparativo > dados.preco">Oferta</span></p>
            <p v-if="personalizado" class="discreto">Preço médio. O valor final sai no orçamento, sem compromisso.</p>
            <template v-else-if="dados.aVista">
              <p class="vista">{{ moeda(precoVista) }} no Pix ou boleto</p>
              <p class="discreto">ou {{ dados.parcelas }}x de {{ moeda(parcela) }} no cartão</p>
            </template>
          </div>

          <ul class="prazos">
            <li><Truck :size="20" aria-hidden="true" />{{ textoPrazo(dados) }}</li>
            <li><Package :size="20" aria-hidden="true" />{{ estoqueTexto }}</li>
          </ul>

          <fieldset v-for="eixo in dados.variacoes" :key="eixo.id" class="eixo">
            <legend>{{ eixo.nome }}: <span>{{ escolha[eixo.id] }}</span></legend>
            <button
              v-for="opc in eixo.opcoes"
              :key="opc.id"
              type="button"
              :class="eixo.tipo === 'cor' ? 'amostra' : 'opcao'"
              :aria-label="opc.nome"
              :aria-pressed="escolha[eixo.id] === opc.nome"
              :title="opc.nome"
              @click="escolha[eixo.id] = opc.nome"
            >
              <span v-if="eixo.tipo === 'cor'" :style="{ background: opc.hex }"></span>
              <template v-else>{{ opc.nome }}</template>
            </button>
          </fieldset>

          <section v-if="dados.personalizavel && dados.etapas.length" class="formulario personalizar">
            <h2>Personalize a sua</h2>
            <label v-for="etapa in dados.etapas" :key="etapa.id" class="campo">
              <span>{{ etapa.nome }}<template v-if="etapa.acresce > 0"> (+{{ moeda(etapa.acresce) }})</template></span>
              <span v-if="etapa.tipo === 'arquivo'" class="arquivo">
                <input class="so-leitor" type="file" accept="image/*" @change="nomeArquivo(etapa.id, $event)" />
                <span class="botao-linha"><ImageUp :size="20" aria-hidden="true" />Escolher imagem</span>
                <small>{{ arquivos[etapa.id] || "Nenhuma imagem" }}</small>
              </span>
              <input v-else-if="etapa.tipo === 'numero'" v-model="etapaValores[etapa.id]" type="number" min="1" />
              <input v-else v-model="etapaValores[etapa.id]" type="text" />
            </label>
          </section>

          <div v-if="!personalizado" class="compra">
            <SeletorQuantidade v-if="!esgotado" :model-value="qtd" :maximo="maxQtd" @update:model-value="definirQuantidade" />
            <button class="botao" type="button" :disabled="esgotado || enviando" @click="adicionar('checkout')">{{ esgotado ? "Esgotado" : "Comprar agora" }}</button>
            <button v-if="!esgotado" class="botao-linha" type="button" :disabled="enviando" @click="adicionar('toast')"><ShoppingCart :size="20" aria-hidden="true" />Adicionar ao carrinho</button>
          </div>
          <p v-if="erroCompra" class="erro-campo" role="alert">{{ erroCompra }}</p>

          <button v-if="podeOrcar" type="button" :class="personalizado ? 'botao' : 'botao-linha'" :disabled="enviandoOrcamento" @click="pedirOrcamento">
            {{ enviandoOrcamento ? "Enviando o pedido..." : "Pedir orçamento" }}
          </button>
          <p v-if="erroOrcamento" class="erro-campo" role="alert">{{ erroOrcamento }}</p>

          <section class="frete">
            <h2>Calcule o frete</h2>
            <form @submit.prevent="cotarFrete">
              <input :value="cep" type="text" inputmode="numeric" maxlength="9" autocomplete="postal-code" placeholder="00000-000" aria-label="CEP" @input="digitarCep" />
              <button class="botao-linha" type="submit" :disabled="cotando">{{ cotando ? "Calculando..." : "Calcular" }}</button>
            </form>
            <p v-if="erroFrete" class="erro-campo" role="alert">{{ erroFrete }}</p>
            <ul v-if="opcoesFrete.length" role="status">
              <li v-for="op in opcoesFrete" :key="op.id">
                <span><strong>{{ op.nome }}</strong> em {{ diasUteis(op.dias) }}<small v-if="op.descricao">{{ op.descricao }}</small></span>
                <strong>{{ textoPrecoFrete(op) }}</strong>
              </li>
            </ul>
          </section>

          <p v-if="whats || dados.shopee || dados.mercadoLivre" class="canais">
            <a v-if="whats" :href="whats" target="_blank" rel="noopener"><MessageCircle :size="20" aria-hidden="true" />Tirar dúvida no WhatsApp</a>
            <a v-if="dados.shopee" :href="dados.shopee" target="_blank" rel="noopener">Shopee</a>
            <a v-if="dados.mercadoLivre" :href="dados.mercadoLivre" target="_blank" rel="noopener">Mercado Livre</a>
          </p>
        </div>
      </div>

      <div class="detalhes">
        <section>
          <h2>Sobre a peça</h2>
          <p class="descricao">{{ dados.descricao }}</p>
          <dl>
            <div v-for="item in caracteristicas" :key="item.nome"><dt>{{ item.nome }}</dt><dd>{{ item.valor }}</dd></div>
          </dl>
        </section>

        <section id="avaliacoes">
          <h2>Avaliações</h2>
          <p v-if="!dados.avaliacoes.length" class="discreto">Esta peça ainda não foi avaliada.</p>
          <article v-for="a in dados.avaliacoes" :key="a.id">
            <p class="autor"><strong>{{ a.autor }}</strong> <EstrelasNota :nota="a.nota" /></p>
            <p>{{ a.texto }}</p>
          </article>
        </section>

        <section class="perguntas">
          <h2>Perguntas</h2>
          <form @submit.prevent="enviarPergunta">
            <input v-model="textoPergunta" type="text" required placeholder="Escreva sua pergunta" aria-label="Sua pergunta" />
            <button class="botao-linha" type="submit" :disabled="enviandoPergunta">{{ enviandoPergunta ? "Enviando..." : "Perguntar" }}</button>
          </form>
          <p v-if="erroPergunta" class="erro-campo" role="alert">{{ erroPergunta }}</p>
          <p v-if="!dados.perguntas.length" class="discreto">Ninguém perguntou ainda. A oficina responde aqui mesmo.</p>
          <article v-for="p in dados.perguntas" :key="p.id">
            <p><strong>{{ p.texto }}</strong></p>
            <p class="discreto">{{ p.autor }}</p>
            <p v-if="p.respondida" class="resposta"><strong>Cria Lab:</strong> {{ p.resposta }}</p>
            <p v-else class="resposta discreto">Aguardando resposta</p>
          </article>
        </section>
      </div>

      <section v-if="dados.relacionados.length" class="relacionados">
        <h2>Você também pode gostar</h2>
        <div class="grade-pecas">
          <CartaoProduto v-for="p in dados.relacionados" :key="p.id" :peca="p" />
        </div>
      </section>

      <dialog ref="janelaZoom" class="zoom" aria-label="Foto ampliada" @close="zoom = false" @click="zoom = false">
        <img :src="caminhoMidia(fotoAtual?.arquivo)" :alt="fotoAtual?.legenda || dados.titulo" />
        <button type="button" aria-label="Fechar a foto"><X :size="24" aria-hidden="true" /></button>
      </dialog>
      <div v-if="toast" class="toast" role="status">
        <Check :size="22" aria-hidden="true" />
        <strong>Adicionado ao carrinho</strong>
        <RouterLink to="/carrinho">Ver carrinho</RouterLink>
      </div>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, reactive, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { Check, ChevronRight, Heart, ImageUp, MessageCircle, Package, ShoppingCart, Truck, X, ZoomIn } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import CartaoProduto from "./CartaoProduto.vue";
import EstadoVazio from "./EstadoVazio.vue";
import EstrelasNota from "./EstrelasNota.vue";
import SeletorQuantidade from "./SeletorQuantidade.vue";
import { caminhoMidia, moeda, textoPrazo } from "./home";
import { NOME_DA_LOJA } from "../../app/titulos";
import { useCarrinho, type ItemCarrinho } from "./carrinho";
import { lerToken, useFavoritos } from "./favoritos";
import { diasUteis, mascaraCep, numero } from "../../shared/formato";
import { requisitar } from "../../shared/http";

interface Foto {
  id: number;
  arquivo: string;
  legenda: string;
  ordem: number;
}

interface Opcao {
  id: string;
  nome: string;
  hex: string;
}

interface Eixo {
  id: string;
  nome: string;
  tipo: string;
  opcoes: Opcao[];
}

interface Relacionado {
  id: string;
  titulo: string;
  preco: number;
  modalidadeId: string;
  modalidadeNome: string;
  foto: string | null;
  prazoTipo: string;
  freteGratis: boolean;
  prazoDias: number;
  prazoInicio: string | null;
  prazoFim: string | null;
}

interface OpcaoFrete {
  id: string;
  nome: string;
  preco: number;
  dias: number;
  descricao: string | null;
  gratis: boolean;
}

interface Ficha {
  id: string;
  titulo: string;
  sessao: string;
  descricao: string;
  preco: number;
  precoComparativo: number;
  oferta: boolean;
  aVista: boolean;
  descontoAVista: number;
  parcelas: number;
  estoque: number;
  medidas: string;
  peso: number;
  situacao: string;
  personalizavel: boolean;
  modalidadeId: string;
  modalidadeNome: string;
  categoriaId: string;
  categoriaNome: string;
  prazoTipo: string;
  freteGratis: boolean;
  prazoDias: number;
  prazoInicio: string | null;
  prazoFim: string | null;
  whatsapp: string | null;
  shopee: string | null;
  mercadoLivre: string | null;
  fotos: Foto[];
  variacoes: Eixo[];
  cores: { id: number; nome: string; hex: string }[];
  tamanhos: { id: number; nome: string }[];
  etapas: { id: string; nome: string; tipo: string; acresce: number }[];
  avaliacoes: { id: string; autor: string; nota: number; texto: string }[];
  perguntas: { id: string; autor: string; texto: string; resposta: string; respondida: boolean }[];
  relacionados: Relacionado[];
}

const MEDIDA_PENDENTE = "a confirmar";
const TAMANHO_UNICO = "Único";
const route = useRoute();
const router = useRouter();
const carrinho = useCarrinho();
const favoritos = useFavoritos();
const dados = ref<Ficha | null>(null);
const carregando = ref(true);
const erro = ref("");
const naoEncontrado = ref(false);
const fotoId = ref<number | null>(null);
const zoom = ref(false);
const janelaZoom = ref<HTMLDialogElement | null>(null);
const escolha = reactive<Record<string, string>>({});
const arquivos = reactive<Record<string, string>>({});
const etapaValores = reactive<Record<string, string>>({});
const qtd = ref(1);
const enviando = ref(false);
const erroCompra = ref("");
const toast = ref(false);
const favorito = ref(false);
const enviandoFavorito = ref(false);
const erroFavorito = ref("");
const enviandoOrcamento = ref(false);
const erroOrcamento = ref("");
const textoPergunta = ref("");
const enviandoPergunta = ref(false);
const erroPergunta = ref("");
const cep = ref("");
const cotando = ref(false);
const erroFrete = ref("");
const opcoesFrete = ref<OpcaoFrete[]>([]);
let toastTimer = 0;

const personalizado = computed(() => dados.value?.modalidadeId.toLowerCase() === "personalizado");
const podeOrcar = computed(() => personalizado.value || dados.value?.personalizavel === true);
const sobDemanda = computed(() => dados.value?.modalidadeId.toLowerCase() === "sob-demanda");
const precoVista = computed(() => (dados.value ? dados.value.preco * (1 - dados.value.descontoAVista) : 0));
const parcela = computed(() => {
  if (!dados.value) return 0;
  const n = dados.value.parcelas > 0 ? dados.value.parcelas : 3;
  return dados.value.preco / n;
});
const estoqueTexto = computed(() => {
  if (!dados.value) return "";
  if (personalizado.value) return "Sob encomenda";
  if (sobDemanda.value) return "Impressão após o pedido";
  if (dados.value.situacao === "esgotado" || dados.value.estoque <= 0) return "Sem unidade pronta";
  return dados.value.estoque === 1 ? "Última unidade pronta" : `${dados.value.estoque} unidades prontas`;
});
const notaMedia = computed(() => {
  const avaliacoes = dados.value?.avaliacoes ?? [];
  if (!avaliacoes.length) return 0;
  return avaliacoes.reduce((soma, item) => soma + item.nota, 0) / avaliacoes.length;
});
const caracteristicas = computed(() => {
  const peca = dados.value;
  if (!peca) return [];
  const temEscolhaDeCor = peca.variacoes.some((eixo) => eixo.tipo === "cor");
  const tamanhos = peca.tamanhos.map((item) => item.nome).filter((nome) => nome !== TAMANHO_UNICO);
  return [
    { nome: "Tema", valor: peca.categoriaNome || peca.categoriaId },
    { nome: "Peso", valor: peca.peso > 0 ? `${numero(peca.peso)} g` : "" },
    { nome: "Medidas", valor: peca.medidas === MEDIDA_PENDENTE ? "" : peca.medidas },
    { nome: "Tamanhos", valor: tamanhos.join(", ") },
    { nome: "Cores", valor: temEscolhaDeCor ? "" : peca.cores.map((item) => item.nome).join(", ") },
  ].filter((item) => item.valor);
});
const esgotado = computed(() => {
  if (!dados.value || personalizado.value || sobDemanda.value) return false;
  return dados.value.situacao === "esgotado" || dados.value.estoque <= 0;
});
const maxQtd = computed(() => (dados.value && dados.value.estoque > 0 ? dados.value.estoque : 99));
const fotoAtual = computed(() => dados.value?.fotos.find(f => f.id === fotoId.value) ?? dados.value?.fotos[0] ?? null);
const whats = computed(() => {
  if (!dados.value) return "";
  const base = dados.value.whatsapp || "https://wa.me/";
  return `${base}?text=${encodeURIComponent("Olá, quero saber sobre " + dados.value.titulo)}`;
});

function preparar(ficha: Ficha) {
  fotoId.value = ficha.fotos[0]?.id ?? null;
  zoom.value = false;
  for (const chave of Object.keys(escolha)) delete escolha[chave];
  for (const chave of Object.keys(arquivos)) delete arquivos[chave];
  for (const chave of Object.keys(etapaValores)) delete etapaValores[chave];
  qtd.value = 1;
  erroCompra.value = "";
  for (const eixo of ficha.variacoes) {
    escolha[eixo.id] = eixo.opcoes[0]?.nome ?? "";
  }
}

function definirQuantidade(valor: number) {
  const n = Math.max(1, Math.min(maxQtd.value, Number(valor) || 1));
  qtd.value = n;
}

function coletar() {
  const partes: string[] = [];
  let cor = "";
  let tamanho = "";
  if (!dados.value) return { cor: null as string | null, tamanho: null as string | null, detalhes: null as string | null, arquivoNome: null as string | null };
  for (const eixo of dados.value.variacoes) {
    const valor = (escolha[eixo.id] || "").trim();
    if (!valor) continue;
    partes.push(`${eixo.nome}: ${valor}`);
    if (eixo.tipo === "cor" && !cor) cor = valor;
    else if (!tamanho) tamanho = valor;
  }
  if (dados.value.personalizavel) {
    for (const etapa of dados.value.etapas) {
      if (etapa.tipo === "arquivo") {
        const nome = arquivos[etapa.id];
        if (nome && nome !== "Nenhuma imagem") partes.push(`${etapa.nome}: ${nome}`);
      } else if (etapaValores[etapa.id]) {
        partes.push(`${etapa.nome}: ${etapaValores[etapa.id]}`);
      }
    }
  }
  return {
    cor: cor || null,
    tamanho: tamanho || null,
    detalhes: partes.length ? partes.join(" · ") : null,
    arquivoNome: nomeArquivoEscolhido(),
  };
}

function nomeArquivoEscolhido() {
  if (!dados.value?.personalizavel) return null;
  for (const etapa of dados.value.etapas) {
    if (etapa.tipo !== "arquivo") continue;
    const nome = arquivos[etapa.id];
    if (nome && nome !== "Nenhuma imagem") return nome;
  }
  return null;
}

async function adicionar(destino: "checkout" | "toast") {
  if (!dados.value || esgotado.value || enviando.value) return;
  definirQuantidade(qtd.value);
  enviando.value = true;
  erroCompra.value = "";
  const escolhas = coletar();
  try {
    const resposta = await requisitar("/api/loja/carrinho/itens", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        produtoId: dados.value.id,
        quantidade: qtd.value,
        cor: escolhas.cor,
        tamanho: escolhas.tamanho,
        detalhes: escolhas.detalhes,
        destino,
      }),
      signal: AbortSignal.timeout(8000),
    });
    if (!resposta.ok) throw new Error("falha");
    const item = (await resposta.json()) as ItemCarrinho & { destino: string };
    carrinho.adicionar({ ...item, foto: dados.value.fotos[0]?.arquivo ?? null });
    if (item.destino === "checkout") {
      toast.value = false;
      await router.push("/checkout");
      return;
    }
    toast.value = true;
    window.clearTimeout(toastTimer);
    toastTimer = window.setTimeout(() => {
      toast.value = false;
    }, 4200);
  } catch {
    erroCompra.value = "Não foi possível adicionar ao carrinho.";
  } finally {
    enviando.value = false;
  }
}

function textoPrecoFrete(op: OpcaoFrete) {
  if (op.gratis || op.preco === 0) return "Grátis";
  return moeda(op.preco);
}

function digitarCep(evento: Event) {
  if (!(evento.target instanceof HTMLInputElement)) return;
  cep.value = mascaraCep(evento.target.value);
  evento.target.value = cep.value;
}

async function cotarFrete() {
  if (!dados.value || cotando.value) return;
  cotando.value = true;
  erroFrete.value = "";
  opcoesFrete.value = [];
  try {
    const resposta = await requisitar(
      `/api/loja/produtos/${encodeURIComponent(dados.value.id)}/frete?cep=${encodeURIComponent(cep.value)}`,
      { signal: AbortSignal.timeout(8000) },
    );
    if (!resposta.ok) throw new Error("falha");
    const corpo = (await resposta.json()) as { erro: string | null; opcoes: OpcaoFrete[] };
    if (corpo.erro) {
      erroFrete.value = corpo.erro;
      return;
    }
    opcoesFrete.value = corpo.opcoes ?? [];
  } catch {
    erroFrete.value = "Não foi possível cotar agora.";
  } finally {
    cotando.value = false;
  }
}

async function enviarPergunta() {
  if (!dados.value || enviandoPergunta.value) return;
  enviandoPergunta.value = true;
  erroPergunta.value = "";
  const produtoId = dados.value.id;
  const headers: Record<string, string> = { "Content-Type": "application/json" };
  const token = lerToken();
  if (token) headers.Authorization = `Bearer ${token}`;
  try {
    const resposta = await requisitar(`/api/loja/produtos/${encodeURIComponent(produtoId)}/perguntas`, {
      method: "POST",
      headers,
      body: JSON.stringify({ texto: textoPergunta.value }),
      signal: AbortSignal.timeout(8000),
    });
    if (resposta.status === 400) {
      erroPergunta.value = "Escreva sua pergunta.";
      return;
    }
    if (!resposta.ok) throw new Error("falha");
    const criada = (await resposta.json()) as Ficha["perguntas"][number];
    dados.value.perguntas = [criada, ...dados.value.perguntas];
    textoPergunta.value = "";
  } catch {
    erroPergunta.value = "Não foi possível enviar a pergunta.";
  } finally {
    enviandoPergunta.value = false;
  }
}

async function pedirOrcamento() {
  if (!dados.value || enviandoOrcamento.value) return;
  const produtoId = dados.value.id;
  const token = lerToken();
  if (!token) {
    await router.push({ path: "/conta/entrar", query: { returnUrl: `/produto/${produtoId}` } });
    return;
  }
  enviandoOrcamento.value = true;
  erroOrcamento.value = "";
  const escolhas = coletar();
  try {
    const resposta = await requisitar(`/api/loja/produtos/${encodeURIComponent(produtoId)}/orcamentos`, {
      method: "POST",
      headers: { Authorization: `Bearer ${token}`, "Content-Type": "application/json" },
      body: JSON.stringify({ detalhes: escolhas.detalhes, arquivoNome: escolhas.arquivoNome }),
      signal: AbortSignal.timeout(8000),
    });
    if (resposta.status === 401) {
      await router.push({ path: "/conta/entrar", query: { returnUrl: `/produto/${produtoId}` } });
      return;
    }
    if (!resposta.ok) throw new Error("falha");
    await router.push("/conta/orcamentos");
  } catch {
    erroOrcamento.value = "Não foi possível pedir o orçamento.";
  } finally {
    enviandoOrcamento.value = false;
  }
}

function nomeArquivo(id: string, evento: Event) {
  const campo = evento.target;
  if (!(campo instanceof HTMLInputElement)) return;
  arquivos[id] = campo.files?.[0]?.name || "Nenhuma imagem";
}

async function sincronizarFavorito(produtoId: string) {
  erroFavorito.value = "";
  const token = lerToken();
  if (!token) {
    favorito.value = favoritos.tem(produtoId);
    return;
  }
  try {
    const resposta = await requisitar(`/api/loja/favoritos/${encodeURIComponent(produtoId)}`, {
      headers: { Authorization: `Bearer ${token}` },
      signal: AbortSignal.timeout(8000),
    });
    if (!resposta.ok) throw new Error("falha");
    const corpo = (await resposta.json()) as { favorito: boolean };
    favorito.value = corpo.favorito;
  } catch {
    erroFavorito.value = "Não foi possível carregar o favorito.";
  }
}

async function alternarFavorito() {
  if (!dados.value || enviandoFavorito.value) return;
  const produtoId = dados.value.id;
  const token = lerToken();
  if (!token) {
    favorito.value = favoritos.alternar(produtoId);
    erroFavorito.value = "";
    return;
  }
  enviandoFavorito.value = true;
  erroFavorito.value = "";
  try {
    const resposta = await requisitar(`/api/loja/favoritos/${encodeURIComponent(produtoId)}`, {
      method: "POST",
      headers: { Authorization: `Bearer ${token}` },
      signal: AbortSignal.timeout(8000),
    });
    if (!resposta.ok) throw new Error("falha");
    const corpo = (await resposta.json()) as { favorito: boolean };
    favorito.value = corpo.favorito;
  } catch {
    erroFavorito.value = "Não foi possível salvar o favorito.";
  } finally {
    enviandoFavorito.value = false;
  }
}

async function carregar() {
  carregando.value = true;
  erro.value = "";
  naoEncontrado.value = false;
  dados.value = null;
  favorito.value = false;
  erroFavorito.value = "";
  erroOrcamento.value = "";
  erroPergunta.value = "";
  cep.value = "";
  erroFrete.value = "";
  opcoesFrete.value = [];
  const id = String(route.params.id ?? "");
  try {
    const resposta = await requisitar(`/api/loja/produtos/${encodeURIComponent(id)}`, { signal: AbortSignal.timeout(8000) });
    if (resposta.status === 404) {
      naoEncontrado.value = true;
      return;
    }
    if (!resposta.ok) throw new Error("falha");
    const ficha = (await resposta.json()) as Ficha;
    dados.value = ficha;
    document.title = `${ficha.titulo} | ${NOME_DA_LOJA}`;
    preparar(ficha);
    await sincronizarFavorito(ficha.id);
  } catch {
    erro.value = "Não foi possível carregar a peça.";
  } finally {
    carregando.value = false;
  }
}

watch(zoom, (abrir) => {
  if (abrir) janelaZoom.value?.showModal();
  else janelaZoom.value?.close();
});
watch(() => route.params.id, (id) => {
  if (id) void carregar();
});
onBeforeUnmount(() => window.clearTimeout(toastTimer));
void carregar();
</script>

<style scoped>
.carregando {
  min-height: 60vh;
}

.trilha {
  display: flex;
  flex-wrap: wrap;
  gap: 0.25rem 0.4rem;
  align-items: center;
  margin: -0.75rem 0 1rem;
  color: var(--tinta-suave);
  font-size: 0.925rem;
}

.trilha a {
  display: inline-flex;
  align-items: center;
  min-height: 40px;
  color: inherit;
}

.ficha {
  display: grid;
  gap: 1.75rem;
}

.galeria {
  display: grid;
  gap: 0.75rem;
  min-width: 0;
}

.principal {
  position: relative;
  width: 100%;
  padding: 0;
  overflow: hidden;
  border: 0;
  border-radius: var(--raio);
  background: var(--fundo-suave);
  cursor: zoom-in;
}

.principal img {
  display: block;
  width: 100%;
  aspect-ratio: 1;
  object-fit: cover;
}

.lupa {
  position: absolute;
  right: 0.9rem;
  bottom: 0.9rem;
  display: grid;
  place-items: center;
  width: 44px;
  height: 44px;
  border-radius: 50%;
  background: #fff;
  color: var(--tinta);
}

.miniaturas {
  display: flex;
  gap: 0.6rem;
  overflow-x: auto;
  padding: 3px;
}

.miniaturas button {
  flex: none;
  width: 76px;
  height: 76px;
  padding: 0;
  overflow: hidden;
  border: 2px solid transparent;
  border-radius: 10px;
  background: none;
  cursor: pointer;
}

.miniaturas button[aria-pressed="true"] {
  border-color: var(--acao);
}

.miniaturas img {
  display: block;
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.info {
  display: grid;
  gap: 1.25rem;
  align-content: start;
  min-width: 0;
}

.titulo {
  display: flex;
  gap: 1rem;
  align-items: start;
  justify-content: space-between;
}

.favorito {
  display: grid;
  flex: none;
  place-items: center;
  width: 48px;
  height: 48px;
  border: 1px solid var(--linha);
  border-radius: 50%;
  background: #fff;
  color: var(--tinta);
  cursor: pointer;
}

.favorito:hover {
  border-color: var(--tinta);
}

.favorito[aria-pressed="true"] {
  color: #c32f1f;
}

.nota {
  display: inline-flex;
  gap: 0.5rem;
  align-items: center;
  width: fit-content;
  margin-top: -0.75rem;
  color: var(--tinta-suave);
}

.valores s {
  color: var(--tinta-suave);
}

.preco {
  display: flex;
  gap: 0.75rem;
  align-items: center;
  font-family: var(--fonte-titulo);
  font-size: 2.3rem;
  font-weight: 750;
  line-height: 1.15;
}

.preco span {
  padding: 0.15rem 0.6rem;
  border-radius: 6px;
  background: var(--laranja);
  font-family: var(--fonte);
  font-size: 0.925rem;
  font-weight: 650;
}

.vista {
  margin-top: 0.35rem;
  color: var(--verde);
  font-size: 1.1rem;
  font-weight: 650;
}

.prazos {
  display: grid;
  gap: 0.5rem;
  margin: 0;
  padding: 1rem 0;
  border-block: 1px solid var(--linha);
  list-style: none;
}

.prazos li {
  display: flex;
  gap: 0.6rem;
  align-items: center;
}

.prazos svg {
  flex: none;
  color: var(--verde);
}

.eixo {
  display: flex;
  flex-wrap: wrap;
  gap: 0.6rem;
  margin: 0;
  padding: 0;
  border: 0;
}

.eixo legend {
  margin-bottom: 0.6rem;
  padding: 0;
  font-weight: 650;
}

.eixo legend span {
  font-weight: 400;
}

.amostra {
  width: 44px;
  height: 44px;
  padding: 4px;
  border: 2px solid transparent;
  border-radius: 50%;
  background: none;
  cursor: pointer;
}

.amostra span {
  display: block;
  width: 100%;
  height: 100%;
  border: 1px solid rgb(27 36 48 / 25%);
  border-radius: 50%;
}

.amostra:hover {
  border-color: var(--linha-campo);
}

.amostra[aria-pressed="true"] {
  border-color: var(--tinta);
}

.opcao {
  min-width: 48px;
  min-height: 44px;
  padding: 0 1rem;
  border: 1px solid var(--linha-campo);
  border-radius: var(--raio-campo);
  background: #fff;
  color: var(--tinta);
  font: inherit;
  font-weight: 550;
  cursor: pointer;
}

.opcao[aria-pressed="true"] {
  border-color: var(--tinta);
  background: var(--tinta);
  color: #fff;
}

.personalizar {
  padding: 1.25rem;
  border-radius: var(--raio);
  background: var(--fundo-suave);
}

.arquivo {
  position: relative;
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  align-items: center;
}

.arquivo input:focus-visible + .botao-linha {
  outline: 3px solid var(--verde);
  outline-offset: 2px;
}

.compra {
  display: grid;
  gap: 0.7rem;
}

.frete {
  display: grid;
  gap: 0.75rem;
}

.frete h2 {
  font-size: 1.1rem;
}

.frete form,
.perguntas form {
  display: flex;
  gap: 0.6rem;
}

.frete input {
  max-width: 11rem;
}

.frete ul {
  display: grid;
  margin: 0;
  padding: 0;
  list-style: none;
}

.frete li {
  display: flex;
  gap: 1rem;
  justify-content: space-between;
  padding: 0.7rem 0;
  border-bottom: 1px solid var(--linha);
}

.frete small {
  display: block;
  color: var(--tinta-suave);
  font-size: 0.875rem;
}

.canais {
  display: flex;
  flex-wrap: wrap;
  gap: 0 1.25rem;
}

.canais a {
  display: inline-flex;
  gap: 0.45rem;
  align-items: center;
  min-height: 44px;
  font-weight: 600;
}

.detalhes {
  display: grid;
  gap: 2.75rem;
  margin-top: 3.5rem;
  padding-top: 2.5rem;
  border-top: 1px solid var(--linha);
}

.detalhes section {
  display: grid;
  gap: 1rem;
  align-content: start;
}

.descricao {
  max-width: 65ch;
  white-space: pre-line;
}

dl {
  margin: 0;
}

dl div {
  display: grid;
  grid-template-columns: 8rem 1fr;
  gap: 1rem;
  padding: 0.6rem 0;
  border-bottom: 1px solid var(--linha);
}

dt {
  color: var(--tinta-suave);
}

dd {
  margin: 0;
}

.autor {
  display: flex;
  flex-wrap: wrap;
  gap: 0.25rem 0.75rem;
  align-items: center;
}

.perguntas article + article {
  padding-top: 1rem;
  border-top: 1px solid var(--linha);
}

.resposta {
  margin-top: 0.5rem;
  padding: 0.7rem 0.9rem;
  border-radius: var(--raio-campo);
  background: var(--fundo-suave);
}

.relacionados {
  margin-top: 4rem;
}

.relacionados h2 {
  margin-bottom: 1.25rem;
}

.zoom {
  width: 100vw;
  max-width: none;
  height: 100dvh;
  max-height: none;
  margin: 0;
  padding: 1rem;
  border: 0;
  background: rgb(14 20 28 / 92%);
  cursor: zoom-out;
}

.zoom[open] {
  display: grid;
  place-items: center;
}

.zoom img {
  max-width: 100%;
  max-height: calc(100dvh - 2rem);
  border-radius: 8px;
}

.zoom button {
  position: absolute;
  top: 1rem;
  right: 1rem;
  display: grid;
  place-items: center;
  width: 48px;
  height: 48px;
  border: 0;
  border-radius: 50%;
  background: #fff;
  color: var(--tinta);
  cursor: pointer;
}

.toast {
  position: fixed;
  right: 1rem;
  bottom: 1rem;
  z-index: 40;
  display: flex;
  gap: 0.75rem;
  align-items: center;
  max-width: calc(100% - 2rem);
  padding: 0.6rem 1.1rem;
  border-radius: var(--raio);
  background: var(--tinta);
  color: #fff;
  box-shadow: var(--sombra);
  animation: surgir 0.35s var(--saida);
}

.toast a {
  display: inline-flex;
  align-items: center;
  min-height: 44px;
  color: #ffc698;
  font-weight: 650;
}

@keyframes surgir {
  from {
    transform: translateY(1.5rem);
  }
}

@media (min-width: 900px) {
  .ficha {
    grid-template-columns: minmax(0, 1.15fr) minmax(0, 1fr);
    gap: 3.5rem;
    align-items: start;
  }

  .galeria {
    position: sticky;
    top: 100px;
  }

  .compra {
    grid-template-columns: auto 1fr;
  }

  .compra > .botao-linha,
  .compra > .botao:nth-child(1) {
    grid-column: 1 / -1;
  }

  .detalhes {
    grid-template-columns: 1fr 1fr;
    gap: 3rem 3.5rem;
  }

  .perguntas {
    grid-column: 1 / -1;
    max-width: 720px;
  }
}
</style>
