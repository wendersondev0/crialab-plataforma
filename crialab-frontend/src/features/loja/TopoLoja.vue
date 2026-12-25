<template>
  <header class="topo">
    <div class="faixa">
      <button class="acao hamburguer" type="button" aria-label="Abrir menu" :aria-expanded="gaveta" aria-controls="menu-gaveta" @click="gaveta = true">
        <MenuIcone :size="24" aria-hidden="true" />
      </button>
      <RouterLink class="logo" to="/"><img src="/loja/logo.webp" alt="Cria Lab DM, página inicial" width="121" height="40" /></RouterLink>
      <nav class="categorias" aria-label="Produtos">
        <RouterLink v-for="item in MODALIDADES" :key="item.id" :to="{ path: '/produtos', query: { ModalidadeFiltro: item.id } }" :aria-current="rota.query.ModalidadeFiltro === item.id ? 'page' : undefined">{{ item.nome }}</RouterLink>
      </nav>
      <form class="busca" role="search" @submit.prevent="buscar">
        <input v-model="texto" type="search" aria-label="Buscar peças" placeholder="O que você procura?" />
        <button aria-label="Buscar"><Search :size="20" aria-hidden="true" /></button>
      </form>
      <div ref="menus" class="acoes">
        <div v-if="entrou" class="menu notificacoes">
          <button class="acao" type="button" aria-label="Notificações" :aria-expanded="aberto" @click="alternar">
            <Bell :size="22" aria-hidden="true" />
            <span v-if="itens.length" class="selo">{{ itens.length }}</span>
          </button>
          <div v-if="aberto" class="popup">
            <strong>Notificações</strong>
            <p v-if="carregando" class="discreto">Carregando as notificações...</p>
            <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />
            <p v-else-if="!itens.length" class="discreto">Tudo em dia por aqui.</p>
            <template v-else>
              <RouterLink v-for="(item, indice) in itens" :key="indice" :to="item.href" @click="aberto = false">{{ item.texto }}</RouterLink>
            </template>
          </div>
        </div>
        <div class="menu conta">
          <button class="acao" type="button" :aria-label="entrou ? `Conta de ${nomeConta}` : 'Entrar ou criar conta'" :aria-expanded="contaAberta" @click="alternarConta">
            <UserRound :size="22" aria-hidden="true" />
            <span class="nome">{{ entrou ? nomeConta : "Entrar" }}</span>
          </button>
          <div v-if="contaAberta" class="popup">
            <template v-if="entrou">
              <RouterLink v-for="item in CONTA" :key="item.para" :to="item.para" @click="contaAberta = false">{{ item.nome }}</RouterLink>
              <RouterLink v-if="administrador" to="/admin" @click="contaAberta = false">Administração</RouterLink>
              <RouterLink class="separado" to="/conta/sair" @click="contaAberta = false">Sair</RouterLink>
            </template>
            <template v-else>
              <RouterLink class="botao" to="/conta/entrar" @click="contaAberta = false">Entrar</RouterLink>
              <RouterLink class="botao-linha" to="/conta/cadastrar" @click="contaAberta = false">Criar conta</RouterLink>
            </template>
          </div>
        </div>
        <RouterLink class="acao" to="/carrinho" :aria-label="rotuloCarrinho">
          <ShoppingCart :size="22" aria-hidden="true" />
          <span v-if="quantidadeCarrinho" class="selo">{{ quantidadeCarrinho }}</span>
          <span class="nome">Carrinho</span>
        </RouterLink>
      </div>
    </div>
    <p v-if="!conectado" class="sem-rede" role="status">Sem conexão com a loja. Os menus e o carrinho continuam, mas preços e pedidos precisam de rede.</p>
  </header>

  <dialog id="menu-gaveta" ref="dialogo" class="gaveta" aria-label="Menu da loja" @close="gaveta = false" @click.self="gaveta = false">
    <div class="painel">
      <div class="cabeca">
        <img src="/loja/logo.webp" alt="" width="121" height="40" />
        <button class="acao" type="button" aria-label="Fechar menu" @click="gaveta = false"><X :size="24" aria-hidden="true" /></button>
      </div>
      <nav aria-label="Loja">
        <RouterLink to="/">Início</RouterLink>
        <RouterLink v-for="item in MODALIDADES" :key="item.id" :to="{ path: '/produtos', query: { ModalidadeFiltro: item.id } }">{{ item.nome }}</RouterLink>
        <RouterLink to="/sobre">Sobre a Cria Lab</RouterLink>
        <RouterLink to="/contato">Ajuda e contato</RouterLink>
      </nav>
      <nav aria-label="Minha conta">
        <template v-if="entrou">
          <RouterLink v-for="item in CONTA" :key="item.para" :to="item.para">{{ item.nome }}</RouterLink>
          <RouterLink v-if="administrador" to="/admin">Administração</RouterLink>
          <RouterLink to="/conta/sair">Sair</RouterLink>
        </template>
        <template v-else>
          <RouterLink to="/conta/entrar">Entrar</RouterLink>
          <RouterLink to="/conta/cadastrar">Criar conta</RouterLink>
        </template>
      </nav>
    </div>
  </dialog>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { Bell, Menu as MenuIcone, Search, ShoppingCart, UserRound, X } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import { useCarrinho } from "./carrinho";
import { lerToken } from "./favoritos";
import { requisitar } from "../../shared/http";
import { conectado } from "../../shared/rede";

interface Aviso {
  texto: string;
  href: string;
}

const MODALIDADES = [
  { id: "pronta-entrega", nome: "Pronta Entrega" },
  { id: "sob-demanda", nome: "Sob Demanda" },
  { id: "personalizado", nome: "Personalizados" },
];
const CONTA = [
  { nome: "Meus pedidos", para: "/conta/pedidos" },
  { nome: "Orçamentos", para: "/conta/orcamentos" },
  { nome: "Favoritos", para: "/conta/favoritos" },
  { nome: "Perguntas", para: "/conta/perguntas" },
  { nome: "Meus dados", para: "/conta" },
];
const rota = useRoute();
const router = useRouter();
const texto = ref("");
const carrinho = useCarrinho();
const aberto = ref(false);
const contaAberta = ref(false);
const gaveta = ref(false);
const dialogo = ref<HTMLDialogElement | null>(null);
const menus = ref<HTMLElement | null>(null);
const carregando = ref(false);
const erro = ref("");
const itens = ref<Aviso[]>([]);
const administrador = ref(false);
const entrou = ref(false);
const nomeCompleto = ref("");
const emailConta = ref("");
const nomeConta = computed(() => {
  if (!entrou.value) return "Conta";
  const base = nomeCompleto.value.trim() || emailConta.value.trim();
  if (!base) return "Conta";
  return base.split(" ")[0];
});

const quantidadeCarrinho = computed(() => carrinho.itens.reduce((soma, item) => soma + item.quantidade, 0));
const rotuloCarrinho = computed(() => {
  if (!quantidadeCarrinho.value) return "Carrinho vazio";
  return `Carrinho com ${quantidadeCarrinho.value} ${quantidadeCarrinho.value === 1 ? "item" : "itens"}`;
});

async function buscar() {
  await router.push({ path: "/busca", query: texto.value.trim() ? { q: texto.value.trim() } : {} });
}

function cabecalhos(): Record<string, string> {
  const token = lerToken();
  return token ? { Authorization: `Bearer ${token}` } : {};
}

async function carregar() {
  erro.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/loja/notificacoes", { headers: cabecalhos() });
    if (!resposta.ok) throw new Error("notificacoes");
    const corpo = (await resposta.json()) as { itens?: Aviso[] };
    itens.value = corpo.itens ?? [];
  } catch {
    erro.value = "Não foi possível carregar as notificações.";
  } finally {
    carregando.value = false;
  }
}

async function alternar() {
  aberto.value = !aberto.value;
  if (aberto.value) {
    contaAberta.value = false;
    await carregar();
  }
}

function alternarConta() {
  contaAberta.value = !contaAberta.value;
  if (contaAberta.value) aberto.value = false;
}

async function saberConta() {
  if (!lerToken()) {
    entrou.value = false;
    administrador.value = false;
    nomeCompleto.value = "";
    emailConta.value = "";
    return;
  }
  entrou.value = true;
  try {
    const resposta = await requisitar("/api/conta/eu", { headers: cabecalhos() });
    if (!resposta.ok) return;
    const corpo = (await resposta.json()) as { papeis?: string[]; nomeCompleto?: string | null; email?: string | null };
    administrador.value = (corpo.papeis ?? []).includes("Administrador");
    nomeCompleto.value = corpo.nomeCompleto ?? "";
    emailConta.value = corpo.email ?? "";
  } catch {
    administrador.value = false;
  }
}

function tecla(evento: KeyboardEvent) {
  if (evento.key !== "Escape") return;
  aberto.value = false;
  contaAberta.value = false;
}

function cliqueFora(evento: MouseEvent) {
  if (evento.target instanceof Node && menus.value?.contains(evento.target)) return;
  aberto.value = false;
  contaAberta.value = false;
}

function contaAtualizada() {
  void saberConta();
  if (lerToken()) void carregar();
}

onMounted(() => {
  window.addEventListener("keydown", tecla);
  document.addEventListener("click", cliqueFora);
  window.addEventListener("crialab-conta-atualizada", contaAtualizada);
  contaAtualizada();
});

onUnmounted(() => {
  window.removeEventListener("keydown", tecla);
  document.removeEventListener("click", cliqueFora);
  window.removeEventListener("crialab-conta-atualizada", contaAtualizada);
});

watch(gaveta, (abrir) => {
  if (abrir) dialogo.value?.showModal();
  else dialogo.value?.close();
});

watch(entrou, (dentro) => {
  if (dentro) void carregar();
  else itens.value = [];
});

watch(() => rota.fullPath, () => {
  aberto.value = false;
  contaAberta.value = false;
  gaveta.value = false;
  void saberConta();
});
</script>

<style scoped>
.topo {
  position: sticky;
  top: 0;
  z-index: 20;
  border-bottom: 1px solid var(--linha);
  background: #fff;
}

.faixa {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem 0.25rem;
  align-items: center;
  width: min(1200px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 0.6rem 0;
}

.logo {
  display: block;
  margin-right: auto;
}

.logo img,
.cabeca img {
  display: block;
  width: 121px;
  height: 40px;
}

.acao {
  position: relative;
  display: inline-flex;
  gap: 0.45rem;
  align-items: center;
  justify-content: center;
  min-width: 44px;
  min-height: 44px;
  padding: 0 0.6rem;
  border: 0;
  border-radius: var(--raio-campo);
  background: transparent;
  color: var(--tinta);
  font: inherit;
  font-weight: 600;
  text-decoration: none;
  cursor: pointer;
}

.acao:hover,
.categorias a:hover {
  background: var(--fundo-suave);
}

.acoes {
  display: flex;
}

.nome,
.categorias {
  display: none;
}

.selo + .nome {
  margin-left: 0.45rem;
}

.selo {
  position: absolute;
  top: 0;
  left: 20px;
  display: grid;
  place-items: center;
  min-width: 1.2rem;
  height: 1.2rem;
  padding: 0 0.3rem;
  border-radius: 999px;
  background: var(--acao);
  color: #fff;
  font-size: 0.75rem;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.categorias a {
  display: inline-flex;
  align-items: center;
  min-height: 44px;
  padding: 0 0.75rem;
  border-radius: var(--raio-campo);
  color: var(--tinta);
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
}

.categorias a[aria-current] {
  background: var(--laranja-claro);
  color: #8a3606;
}

.busca {
  position: relative;
  flex: 1 0 100%;
  order: 1;
}

.busca input {
  min-height: 46px;
  padding: 0 3.2rem 0 1rem;
  border-color: transparent;
  background: #eef1f4;
}

.busca button {
  position: absolute;
  top: 1px;
  right: 1px;
  display: grid;
  place-items: center;
  width: 46px;
  height: 44px;
  border: 0;
  border-radius: var(--raio-campo);
  background: transparent;
  color: var(--tinta);
  cursor: pointer;
}

.menu {
  position: relative;
}

.popup {
  position: absolute;
  top: calc(100% + 0.5rem);
  right: 0;
  z-index: 30;
  display: grid;
  gap: 0.25rem;
  width: 260px;
  padding: 0.75rem;
  border: 1px solid var(--linha);
  border-radius: var(--raio);
  background: #fff;
  box-shadow: var(--sombra);
}

.notificacoes .popup {
  right: -56px;
  width: min(320px, calc(100vw - 2rem));
}

.popup > strong {
  padding: 0.25rem 0.6rem;
}

.popup p {
  padding: 0.25rem 0.6rem 0.5rem;
}

.popup a:not(.botao, .botao-linha),
.painel nav a {
  display: flex;
  align-items: center;
  min-height: 44px;
  padding: 0.4rem 0.6rem;
  border-radius: 8px;
  color: var(--tinta);
  font-weight: 550;
  line-height: 1.35;
  text-decoration: none;
}

.popup a:not(.botao, .botao-linha):hover,
.painel nav a:hover {
  background: var(--fundo-suave);
}

.popup .separado {
  margin-top: 0.25rem;
  color: var(--tinta-suave) !important;
}

.sem-rede {
  padding: 0.6rem 1rem;
  background: var(--tinta);
  color: #fff;
  font-weight: 600;
  text-align: center;
}

.gaveta {
  width: min(320px, 88vw);
  max-width: none;
  height: 100dvh;
  max-height: none;
  margin: 0;
  padding: 0;
  border: 0;
  background: #fff;
  color: var(--tinta);
}

.gaveta[open] {
  animation: entrar 0.32s var(--saida);
}

.gaveta::backdrop {
  background: rgb(27 36 48 / 50%);
}

.painel {
  min-height: 100%;
  padding: 0.75rem 1rem 2rem;
}

.cabeca {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.painel nav {
  display: grid;
  padding: 0.75rem 0;
}

.painel nav + nav {
  border-top: 1px solid var(--linha);
}

.painel nav a.router-link-exact-active {
  color: var(--acao);
}

@keyframes entrar {
  from {
    transform: translateX(-100%);
  }
}

@media (min-width: 720px) {
  .busca {
    flex: 1 1 200px;
    order: 0;
  }

  .logo {
    margin-right: 0.5rem;
  }

  .faixa {
    flex-wrap: nowrap;
  }
}

@media (min-width: 1040px) {
  .hamburguer {
    display: none;
  }

  .nome {
    display: inline;
    max-width: 9rem;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  .categorias {
    display: flex;
  }

  .faixa {
    padding: 0.85rem 0;
  }
}
</style>
