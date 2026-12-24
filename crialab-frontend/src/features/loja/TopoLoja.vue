<template>
  <div class="faixa">
    <button class="hamburguer" type="button" aria-label="Abrir menu" :aria-expanded="gaveta" aria-controls="menu-gaveta" @click="gaveta = true">
      Menu
    </button>
    <RouterLink class="logo" to="/"><img :src="LOGO" alt="Cria Lab DM" width="104" height="44" /></RouterLink>
    <nav class="categorias" aria-label="Produtos">
      <RouterLink v-for="item in MODALIDADES" :key="item.id" :to="{ path: '/produtos', query: { ModalidadeFiltro: item.id } }" :aria-current="rota.query.ModalidadeFiltro === item.id ? 'page' : undefined">{{ item.nome }}</RouterLink>
    </nav>
    <form class="busca" role="search" @submit.prevent="buscar">
      <input v-model="texto" type="search" aria-label="Buscar peças" placeholder="Buscar peças" />
      <button>Buscar</button>
    </form>
    <RouterLink class="carrinho" to="/carrinho">Carrinho<span v-if="quantidadeCarrinho" class="selo">{{ quantidadeCarrinho }}</span></RouterLink>
    <div class="notificacoes">
      <button type="button" aria-label="Notificações" :aria-expanded="aberto" aria-haspopup="true" @click="alternar">
        Notificações
        <span v-if="itens.length" class="selo">{{ itens.length }}</span>
      </button>
      <div v-if="aberto" class="popup" role="menu">
        <p v-if="carregando">Carregando as notificações...</p>
        <p v-else-if="erro" class="aviso" role="alert">
          {{ erro }}
          <button type="button" @click="carregar">Tentar de novo</button>
        </p>
        <p v-else-if="!itens.length" class="vazio">Nenhuma notificação.</p>
        <template v-else>
          <RouterLink v-for="(item, indice) in itens" :key="indice" :to="item.href" @click="aberto = false">{{ item.texto }}</RouterLink>
        </template>
      </div>
    </div>
    <div class="conta">
      <button type="button" :aria-label="nomeConta" :aria-expanded="contaAberta" aria-haspopup="true" @click="alternarConta">
        {{ nomeConta }}
      </button>
      <div v-if="contaAberta" class="popup" role="menu">
        <template v-if="entrou">
          <RouterLink to="/conta" @click="contaAberta = false">Minha conta</RouterLink>
          <RouterLink to="/conta/pedidos" @click="contaAberta = false">Meus pedidos</RouterLink>
          <RouterLink to="/conta/favoritos" @click="contaAberta = false">Favoritos</RouterLink>
          <RouterLink to="/conta/orcamentos" @click="contaAberta = false">Orçamentos</RouterLink>
          <RouterLink to="/conta/perguntas" @click="contaAberta = false">Perguntas</RouterLink>
          <RouterLink v-if="administrador" to="/admin" @click="contaAberta = false">Administração</RouterLink>
          <RouterLink to="/conta/sair" @click="contaAberta = false">Sair</RouterLink>
        </template>
        <template v-else>
          <RouterLink to="/conta/entrar" @click="contaAberta = false">Entrar</RouterLink>
          <RouterLink to="/conta/cadastrar" @click="contaAberta = false">Criar conta</RouterLink>
        </template>
      </div>
    </div>
  </div>
  <p v-if="!conectado" class="sem-rede" role="status">Sem conexão com a loja. Os menus e o carrinho continuam, mas preços e pedidos precisam de rede.</p>

  <div v-if="gaveta" id="menu-gaveta" class="gaveta">
    <button class="fundo" type="button" aria-label="Fechar menu" @click="gaveta = false"></button>
    <aside class="painel" role="dialog" aria-modal="true" aria-label="Menu da loja">
      <div class="cabeca">
        <strong>Menu</strong>
        <button type="button" aria-label="Fechar menu" @click="gaveta = false">Fechar</button>
      </div>
      <nav>
        <RouterLink to="/" @click="gaveta = false">Início</RouterLink>
        <RouterLink v-for="item in MODALIDADES" :key="item.id" :to="{ path: '/produtos', query: { ModalidadeFiltro: item.id } }" @click="gaveta = false">{{ item.nome }}</RouterLink>
        <RouterLink to="/sobre" @click="gaveta = false">Sobre a Cria Lab</RouterLink>
        <RouterLink to="/contato" @click="gaveta = false">Ajuda / Contato</RouterLink>
        <RouterLink to="/conta" @click="gaveta = false">Minha conta</RouterLink>
        <RouterLink to="/conta/pedidos" @click="gaveta = false">Meus pedidos</RouterLink>
        <RouterLink to="/conta/favoritos" @click="gaveta = false">Favoritos</RouterLink>
        <RouterLink to="/conta/orcamentos" @click="gaveta = false">Orçamentos</RouterLink>
        <RouterLink to="/conta/perguntas" @click="gaveta = false">Perguntas</RouterLink>
        <RouterLink to="/carrinho" @click="gaveta = false">
          Carrinho
          <span v-if="quantidadeCarrinho" class="selo">{{ quantidadeCarrinho }}</span>
        </RouterLink>
        <RouterLink v-if="administrador" to="/admin" @click="gaveta = false">Administração</RouterLink>
      </nav>
    </aside>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { useCarrinho } from "./carrinho";
import { lerToken } from "./favoritos";
import { requisitar } from "../../shared/http";
import { conectado } from "../../shared/rede";

interface Aviso {
  texto: string;
  href: string;
}

const LOGO = "/marca/logo-colorida.png";
const MODALIDADES = [
  { id: "pronta-entrega", nome: "Pronta Entrega" },
  { id: "sob-demanda", nome: "Sob Demanda" },
  { id: "personalizado", nome: "Personalizados" },
];
const rota = useRoute();
const router = useRouter();
const texto = ref("");
const carrinho = useCarrinho();
const aberto = ref(false);
const contaAberta = ref(false);
const gaveta = ref(false);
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
  gaveta.value = false;
}

function contaAtualizada() {
  void saberConta();
}

onMounted(() => {
  window.addEventListener("keydown", tecla);
  window.addEventListener("crialab-conta-atualizada", contaAtualizada);
  void carregar();
  void saberConta();
});

onUnmounted(() => {
  window.removeEventListener("keydown", tecla);
  window.removeEventListener("crialab-conta-atualizada", contaAtualizada);
});

watch(() => rota.fullPath, () => {
  aberto.value = false;
  contaAberta.value = false;
  gaveta.value = false;
  void saberConta();
});
</script>

<style scoped>
.faixa {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  align-items: center;
  padding: 0.45rem 1rem;
  background: #b8500e;
  color: #fff;
}

.hamburguer,
.notificacoes > button,
.conta > button,
.aviso button,
.cabeca button,
.painel nav a {
  min-height: 44px;
}

.hamburguer,
.notificacoes > button,
.conta > button,
.aviso button,
.cabeca button {
  border: 0;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.16);
  color: #fff;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.hamburguer {
  display: none;
  padding: 0.4rem 0.9rem;
}

.notificacoes,
.conta {
  position: relative;
}

.notificacoes > button,
.conta > button,
.cabeca button {
  padding: 0.4rem 0.9rem;
}

.selo {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 1.4rem;
  margin-left: 0.35rem;
  padding: 0 0.35rem;
  border-radius: 999px;
  background: #fff;
  color: #c65a12;
  font-size: 0.85rem;
}

.popup {
  position: absolute;
  top: calc(100% + 0.4rem);
  right: 0;
  z-index: 30;
  display: grid;
  gap: 0.35rem;
  width: min(320px, calc(100vw - 2rem));
  padding: 0.75rem;
  border-radius: 16px;
  background: #fff;
  color: #1b2430;
  box-shadow: 0 12px 32px rgba(27, 36, 48, 0.18);
}

.popup a,
.vazio,
.aviso {
  margin: 0;
}

.popup a {
  display: block;
  padding: 0.55rem 0.4rem;
  border-radius: 10px;
  color: inherit;
  font-weight: 700;
  text-decoration: none;
}

.popup a:hover {
  background: #f7f4ee;
}

.aviso {
  color: #9b2c2c;
}

.aviso button {
  margin-top: 0.4rem;
  background: #e8772a;
}

.gaveta {
  position: fixed;
  inset: 0;
  z-index: 80;
}

.fundo {
  position: absolute;
  inset: 0;
  border: 0;
  background: rgba(27, 36, 48, 0.48);
  cursor: pointer;
}

.painel {
  position: absolute;
  top: 0;
  left: 0;
  display: flex;
  flex-direction: column;
  width: min(320px, 88vw);
  height: 100%;
  padding: 0.75rem 0.9rem 1.5rem;
  background: #fff;
  color: #1b2430;
}

.cabeca {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding-bottom: 0.75rem;
  border-bottom: 1px solid #eadfce;
}

.cabeca button {
  background: #e8772a;
}

.painel nav {
  display: grid;
  align-content: start;
  overflow: auto;
}

.painel nav a {
  display: flex;
  align-items: center;
  padding: 0.35rem 0.2rem;
  color: inherit;
  font-weight: 700;
  text-decoration: none;
}

.logo img {
  display: block;
  padding: 0.2rem 0.5rem;
  border-radius: 12px;
  background: #fff;
  object-fit: contain;
}

.categorias {
  display: flex;
}

.categorias a,
.carrinho {
  display: inline-flex;
  align-items: center;
  min-height: 44px;
  padding: 0 0.7rem;
  border-radius: 999px;
  color: #fff;
  font-weight: 800;
  text-decoration: none;
}

.categorias a:hover,
.categorias a[aria-current],
.carrinho:hover {
  background: rgba(255, 255, 255, 0.18);
}

.busca {
  display: flex;
  flex: 1 1 180px;
  gap: 0.35rem;
}

.busca input {
  box-sizing: border-box;
  flex: 1;
  min-width: 0;
  min-height: 44px;
  padding: 0 0.9rem;
  border: 0;
  border-radius: 999px;
  font: inherit;
}

.busca button {
  min-height: 44px;
  padding: 0 0.9rem;
  border: 0;
  border-radius: 999px;
  background: #1b2430;
  color: #fff;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.sem-rede {
  margin: 0;
  padding: 0.6rem 1rem;
  background: #1b2430;
  color: #fff;
  font-weight: 700;
}

@media (max-width: 960px) {
  .hamburguer {
    display: inline-flex;
    align-items: center;
  }

  .categorias {
    display: none;
  }

  .logo {
    margin-right: auto;
  }

  .busca {
    order: 1;
    flex-basis: 100%;
  }
}
</style>
