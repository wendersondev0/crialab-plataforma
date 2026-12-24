<template>
  <AdminQuadro titulo="Atendimento ao cliente" intro="Mensagens do contato, perguntas da vitrine e depoimentos." :estado="estado" :abas="abas" @recarregar="carregar">
    <div class="adm-kpis">
      <div><strong>{{ dados.totalMensagens }}</strong><span>mensagens</span></div>
      <div><strong>{{ dados.abertas }}</strong><span>abertas</span></div>
      <div><strong>{{ dados.emAtendimento }}</strong><span>em atendimento</span></div>
      <div><strong>{{ dados.perguntasPendentes }}</strong><span>perguntas sem resposta</span></div>
    </div>

    <form v-if="aba !== 'depoimentos'" class="adm-form" @submit.prevent="carregar">
      <label>Buscar<input v-model="busca" type="search" placeholder="Nome, e-mail ou texto" /></label>
      <label v-if="aba === 'mensagens'">Status
        <select v-model="status" @change="carregar">
          <option value="">Todos</option>
          <option v-for="item in STATUS" :key="item" :value="item">{{ item }}</option>
        </select>
      </label>
      <button class="adm-linha">Filtrar</button>
    </form>

    <template v-if="aba === 'mensagens'">
      <p v-if="!dados.mensagens.length" class="adm-vazio">Nenhuma mensagem encontrada.</p>
      <article v-for="mensagem in dados.mensagens" :key="mensagem.id" class="adm-cartao">
        <div class="adm-topo">
          <div><strong>{{ mensagem.nome }}</strong> · <a :href="`mailto:${mensagem.email}`">{{ mensagem.email }}</a></div>
          <span class="adm-selo" :data-tom="mensagem.status === 'aberto' ? 'alerta' : undefined">{{ mensagem.status }}</span>
        </div>
        <p class="adm-discreto">{{ mensagem.tipo }} · {{ dataHora(mensagem.criadoEm) }}</p>
        <p class="texto">{{ mensagem.texto }}</p>
        <div class="adm-acoes">
          <button v-for="item in STATUS.filter((opcao) => opcao !== mensagem.status)" :key="item" class="adm-linha" :disabled="estado.agindo" @click="mudarStatus(mensagem.id, item)">{{ ROTULOS[item] }}</button>
        </div>
      </article>
    </template>

    <template v-else-if="aba === 'perguntas'">
      <p v-if="!dados.perguntas.length" class="adm-vazio">Nenhuma pergunta encontrada.</p>
      <form v-for="pergunta in dados.perguntas" :key="pergunta.id" class="adm-cartao" @submit.prevent="responder(pergunta)">
        <div class="adm-topo">
          <div><strong>{{ pergunta.autor }}</strong> em <RouterLink :to="`/produto/${pergunta.produtoId}`">{{ pergunta.produto }}</RouterLink></div>
          <span class="adm-selo" :data-tom="pergunta.respondida ? undefined : 'alerta'">{{ pergunta.respondida ? "respondida" : "sem resposta" }}</span>
        </div>
        <p class="adm-discreto">{{ dataHora(pergunta.criadoEm) }}</p>
        <p class="texto">{{ pergunta.texto }}</p>
        <label>Resposta<textarea v-model="pergunta.resposta" rows="2"></textarea></label>
        <div class="adm-acoes"><button class="adm-botao" :disabled="estado.agindo">Publicar resposta</button></div>
      </form>
    </template>

    <template v-else>
      <form class="adm-cartao" @submit.prevent="salvarDepoimento">
        <h2>{{ edicao.id ? "Editar depoimento" : "Novo depoimento" }}</h2>
        <div class="adm-form">
          <label>Autor<input v-model="edicao.autor" required /></label>
          <label class="marca"><input v-model="edicao.podeAparecer" type="checkbox" />Mostrar na loja</label>
          <label class="largo">Texto<textarea v-model="edicao.texto" rows="3" required></textarea></label>
        </div>
        <div class="adm-acoes">
          <button class="adm-botao" :disabled="estado.agindo">Salvar depoimento</button>
          <button v-if="edicao.id" type="button" class="adm-linha" @click="edicao = novoDepoimento()">Cancelar edição</button>
        </div>
      </form>
      <p v-if="!dados.depoimentos.length" class="adm-vazio">Nenhum depoimento cadastrado.</p>
      <article v-for="item in dados.depoimentos" :key="item.id" class="adm-cartao">
        <div class="adm-topo">
          <strong>{{ item.autor }}</strong>
          <span class="adm-selo" :data-tom="item.podeAparecer ? undefined : 'mudo'">{{ item.podeAparecer ? "na loja" : "oculto" }}</span>
        </div>
        <p class="texto">{{ item.texto }}</p>
        <div class="adm-acoes">
          <button class="adm-linha" @click="edicao = { ...item }">Editar</button>
          <button class="adm-linha" :disabled="estado.agindo" @click="alternar(item.id)">{{ item.podeAparecer ? "Ocultar" : "Mostrar" }}</button>
          <button class="adm-linha perigo" :disabled="estado.agindo" @click="remover(item)">Remover</button>
        </div>
      </article>
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import { dataHora } from "../../shared/formato";
import AdminQuadro from "./AdminQuadro.vue";
import { useAdmin } from "./useAdmin";

interface Mensagem { id: string; tipo: string; nome: string; email: string; texto: string; status: string; criadoEm: string }
interface Pergunta { id: string; produtoId: string; produto: string; autor: string; texto: string; resposta: string; criadoEm: string; respondida: boolean }
interface Depoimento { id: string; autor: string; texto: string; podeAparecer: boolean }
interface Atendimento {
  totalMensagens: number;
  abertas: number;
  emAtendimento: number;
  perguntasPendentes: number;
  mensagens: Mensagem[];
  perguntas: Pergunta[];
  depoimentos: Depoimento[];
}

const BASE = "/api/admin/atendimento";
const STATUS = ["aberto", "em atendimento", "resolvido"];
const ROTULOS: Record<string, string> = { aberto: "Reabrir", "em atendimento": "Em atendimento", resolvido: "Resolvido" };
const ABAS = { mensagens: "Mensagens do contato", perguntas: "Perguntas da vitrine", depoimentos: "Depoimentos" };
const rota = useRoute();
const { estado, ler, enviar } = useAdmin();
const busca = ref("");
const status = ref("");
const edicao = ref<Depoimento>(novoDepoimento());
const dados = ref<Atendimento>({ totalMensagens: 0, abertas: 0, emAtendimento: 0, perguntasPendentes: 0, mensagens: [], perguntas: [], depoimentos: [] });
const aba = computed(() => (rota.query.aba === "perguntas" || rota.query.aba === "depoimentos" ? rota.query.aba : "mensagens"));
const abas = computed(() => Object.entries(ABAS).map(([id, nome]) => ({ nome, para: { path: "/admin/atendimento", query: { aba: id } }, ativa: aba.value === id })));

function novoDepoimento(): Depoimento {
  return { id: "", autor: "", texto: "", podeAparecer: true };
}

async function carregar() {
  const filtro = new URLSearchParams({ status: status.value, q: busca.value });
  const corpo = await ler<Atendimento>(`${BASE}?${filtro}`);
  if (!corpo) return;
  corpo.perguntas.forEach((pergunta) => (pergunta.respondida = pergunta.resposta.trim() !== ""));
  dados.value = corpo;
}

async function mudarStatus(id: string, novo: string) {
  if (await enviar("POST", `${BASE}/mensagens/${id}/status`, { status: novo }, "Status da mensagem atualizado.")) await carregar();
}

async function responder(pergunta: Pergunta) {
  if (await enviar("POST", `${BASE}/perguntas/${pergunta.id}/responder`, { resposta: pergunta.resposta }, "Resposta publicada.")) await carregar();
}

async function salvarDepoimento() {
  const { id, ...corpo } = edicao.value;
  const salvou = id
    ? await enviar("PUT", `${BASE}/depoimentos/${id}`, corpo, "Depoimento salvo.")
    : await enviar("POST", `${BASE}/depoimentos`, corpo, "Depoimento salvo.");
  if (!salvou) return;
  edicao.value = novoDepoimento();
  await carregar();
}

async function alternar(id: string) {
  if (await enviar("POST", `${BASE}/depoimentos/${id}/alternar`, undefined, "Depoimento atualizado.")) await carregar();
}

async function remover(item: Depoimento) {
  if (!window.confirm(`Remover o depoimento de ${item.autor}?`)) return;
  if (await enviar("DELETE", `${BASE}/depoimentos/${item.id}`, undefined, "Depoimento removido.")) await carregar();
}

onMounted(carregar);
</script>

<style scoped>
.texto { white-space: pre-line; }
</style>
