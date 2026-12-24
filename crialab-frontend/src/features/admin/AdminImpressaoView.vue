<template>
  <AdminQuadro titulo="Impressão" intro="Mesa das impressoras, fila, qualidade e manutenção." :estado="estado" :abas="abas" @recarregar="carregar">
    <template v-if="dados">
      <div class="adm-kpis">
        <div><strong>{{ dados.imprimindo }}</strong><span>imprimindo</span></div>
        <div><strong>{{ dados.naFila }}</strong><span>na fila</span></div>
        <div><strong>{{ dados.choques }}</strong><span>com choque de horário</span></div>
        <div><strong>{{ porcento(dados.taxaFalha) }}</strong><span>taxa de falha</span></div>
        <div><strong>{{ numero(dados.horas) }} h</strong><span>concluídas</span></div>
        <div><strong>{{ numero(dados.gramas / 1000, 2) }} kg</strong><span>impressos</span></div>
      </div>

      <section v-if="aba === 'mesa'" class="adm-grade">
        <article v-for="maquina in dados.maquinas" :key="maquina.id" class="adm-cartao">
          <div class="adm-topo"><strong>{{ maquina.nome }}</strong><span class="adm-selo" :data-tom="maquina.rotulo === 'Com erro' ? 'alerta' : undefined">{{ maquina.rotulo }}</span></div>
          <p class="adm-discreto">{{ maquina.sucessos + maquina.falhas }} concluídas · {{ numero(maquina.horas) }} h · {{ numero(maquina.gramas) }} g</p>
          <p v-if="!daMesa(maquina.id).length" class="adm-discreto">Sem trabalho aberto.</p>
          <AdminTrabalho v-for="job in daMesa(maquina.id)" :key="job.id" :job="job" :ocupado="estado.agindo" @status="mudarStatus" @concluir="concluir" />
        </article>
      </section>

      <template v-else-if="aba === 'fila' || aba === 'historico'">
        <details v-if="aba === 'fila'" class="adm-cartao">
          <summary>Novo trabalho</summary>
          <form class="adm-form" @submit.prevent="criar">
            <label>Máquina<select v-model="novo.maquinaId" required><option v-for="item in dados.maquinas" :key="item.id" :value="item.id">{{ item.nome }}</option></select></label>
            <label>Produto<select v-model="novo.produtoId"><option value="">Peça avulsa</option><option v-for="item in dados.produtos" :key="item.id" :value="item.id">{{ item.titulo }}</option></select></label>
            <label>Peso previsto (g)<input v-model.number="novo.peso" type="number" min="0" step="0.1" required /></label>
            <label>Início<input v-model="novo.inicio" type="datetime-local" required /></label>
            <label>Fim<input v-model="novo.fim" type="datetime-local" required /></label>
            <button class="adm-botao" :disabled="estado.agindo">Colocar na fila</button>
          </form>
        </details>
        <form class="adm-form" @submit.prevent="carregar">
          <label>Buscar<input v-model="filtro.q" type="search" placeholder="Peça, máquina ou status" /></label>
          <label>Máquina<select v-model="filtro.maquina" @change="carregar"><option value="">Todas</option><option v-for="item in dados.maquinas" :key="item.id" :value="item.id">{{ item.nome }}</option></select></label>
          <label v-if="aba === 'fila'">Status<select v-model="filtro.status" @change="carregar"><option value="">Todos</option><option v-for="item in STATUS" :key="item" :value="item">{{ item }}</option></select></label>
          <button class="adm-linha">Filtrar</button>
        </form>
        <p v-if="!lista.length" class="adm-vazio">Nenhum trabalho encontrado.</p>
        <div class="adm-grade"><article v-for="job in lista" :key="job.id" class="adm-cartao"><AdminTrabalho :job="job" :ocupado="estado.agindo" @status="mudarStatus" @concluir="concluir" /></article></div>
      </template>

      <template v-else-if="aba === 'qualidade'">
        <div class="adm-acoes"><button class="adm-botao" :disabled="estado.agindo" @click="copiarTaxa">Usar {{ porcento(dados.taxaFalha) }} como taxa de falha dos orçamentos</button></div>
        <div class="adm-grade qualidade">
          <article v-for="maquina in dados.maquinas" :key="maquina.id" class="adm-cartao">
            <strong>{{ maquina.nome }}</strong>
            <p>{{ maquina.sucessos }} certas · {{ maquina.falhas }} com falha</p>
            <div class="adm-barra"><i :style="{ width: `${acerto(maquina)}%` }"></i></div>
            <p class="adm-discreto">{{ maquina.sucessos + maquina.falhas ? `${acerto(maquina)}% de acerto` : "Sem impressão concluída" }}</p>
            <ul v-if="maquina.motivos.length"><li v-for="(motivo, indice) in maquina.motivos" :key="indice">{{ motivo }}</li></ul>
          </article>
        </div>
      </template>

      <form v-else class="adm-cartao" @submit.prevent="lancarManutencao">
        <p>O valor entra no Financeiro como gasto fixo do mês atual.</p>
        <div class="adm-form">
          <label>Tipo<select v-model="manutencao.tipo"><option v-for="tipo in dados.tiposManutencao" :key="tipo">{{ tipo }}</option></select></label>
          <label>Máquina<select v-model="manutencao.maquinaId"><option value="">Sem máquina</option><option v-for="item in dados.maquinas" :key="item.id" :value="item.id">{{ item.nome }}</option></select></label>
          <label>Valor (R$)<input v-model.number="manutencao.valor" type="number" min="0" step="0.01" required /></label>
          <button class="adm-botao" :disabled="estado.agindo">Lançar manutenção</button>
        </div>
      </form>
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from "vue";
import { useRoute } from "vue-router";
import { numero, paraCampoDataHora, porcento } from "../../shared/formato";
import AdminQuadro from "./AdminQuadro.vue";
import AdminTrabalho, { type Conclusao, type Trabalho } from "./AdminTrabalho.vue";
import { useAdmin } from "./useAdmin";

interface Maquina { id: string; nome: string; rotulo: string; sucessos: number; falhas: number; horas: number; gramas: number; motivos: string[] }
interface Impressao {
  naFila: number; imprimindo: number; choques: number; taxaFalha: number; horas: number; gramas: number;
  maquinas: Maquina[]; mesa: Trabalho[]; trabalhos: Trabalho[]; produtos: { id: string; titulo: string }[]; tiposManutencao: string[];
}

const BASE = "/api/admin/impressao";
const HORAS_PADRAO = 3;
const STATUS = ["na fila", "imprimindo", "pausada", "erro", "concluida", "cancelada"];
const ABAS = { mesa: "Mesa", fila: "Fila", qualidade: "Qualidade", historico: "Histórico", manutencao: "Manutenção" };
const rota = useRoute();
const { estado, ler, enviar } = useAdmin();
const dados = ref<Impressao | null>(null);
const filtro = reactive({ maquina: "", status: "", q: "" });
const novo = reactive({ maquinaId: "", produtoId: "", peso: 40, ...janelaPadrao() });
const manutencao = reactive({ tipo: "Bico", maquinaId: "", valor: 0 });
const aba = computed(() => (Object.keys(ABAS).includes(String(rota.query.aba)) ? String(rota.query.aba) : "mesa"));
const abas = computed(() => Object.entries(ABAS).map(([id, nome]) => ({ nome, para: { path: "/admin/impressao", query: { aba: id } }, ativa: aba.value === id })));
const lista = computed(() => (dados.value?.trabalhos ?? []).filter((job) => aba.value === "fila" || job.status === "concluida"));

function janelaPadrao() {
  const agora = new Date();
  const fim = new Date(agora);
  fim.setHours(fim.getHours() + HORAS_PADRAO);
  return { inicio: paraCampoDataHora(agora), fim: paraCampoDataHora(fim) };
}

function daMesa(maquinaId: string) {
  return (dados.value?.mesa ?? []).filter((job) => job.maquinaId === maquinaId);
}

function acerto(maquina: Maquina) {
  const total = maquina.sucessos + maquina.falhas;
  return total ? Math.round((maquina.sucessos / total) * 100) : 0;
}

async function carregar() {
  dados.value = (await ler<Impressao>(`${BASE}?${new URLSearchParams(filtro)}`)) ?? dados.value;
}

async function mudarStatus(id: string, status: string) {
  const mensagem = status === "cancelada" ? "Trabalho cancelado." : "Status atualizado.";
  if (await enviar("POST", `${BASE}/${id}/status`, { status }, mensagem)) await carregar();
}

async function concluir(id: string, corpo: Conclusao) {
  const mensagem = corpo.sucesso ? "Impressão concluída com sucesso." : "Falha registrada. Filamento baixado.";
  if (await enviar("POST", `${BASE}/${id}/concluir`, corpo, mensagem)) await carregar();
}

async function criar() {
  const corpo = { ...novo, inicio: new Date(novo.inicio).toISOString(), fim: new Date(novo.fim).toISOString() };
  if (!(await enviar("POST", BASE, corpo, "Trabalho colocado na fila."))) return;
  Object.assign(novo, { produtoId: "", ...janelaPadrao() });
  await carregar();
}

async function copiarTaxa() {
  await enviar("POST", `${BASE}/taxa-falha`, undefined, "Taxa de falha copiada para o Sistema.");
}

async function lancarManutencao() {
  if (await enviar("POST", `${BASE}/manutencao`, manutencao, "Despesa de manutenção lançada no Financeiro.")) manutencao.valor = 0;
}

onMounted(carregar);
</script>

<style scoped>
.qualidade { margin-top: 1rem; }
</style>
