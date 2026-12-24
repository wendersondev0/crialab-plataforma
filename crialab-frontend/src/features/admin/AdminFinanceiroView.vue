<template>
  <AdminQuadro titulo="Financeiro" intro="Resultado, caderno, contas e metas da oficina." :estado="estado" :abas="abas" @recarregar="carregar">
    <template v-if="dados">
      <form class="adm-form" @submit.prevent>
        <label>Período<select :value="dados.periodo" @change="mudar({ periodo: valorDe($event) })"><option value="mes">Mês</option><option value="ano">Ano</option><option value="geral">Geral</option></select></label>
        <label v-if="dados.periodo !== 'geral'">Ano<select :value="dados.ano" @change="mudar({ ano: valorDe($event), mes: undefined })"><option v-for="ano in dados.anos" :key="ano">{{ ano }}</option></select></label>
        <label v-if="dados.periodo === 'mes'">Mês<select :value="dados.mes" @change="mudar({ mes: valorDe($event) })"><option v-for="mes in dados.meses" :key="mes" :value="mes">{{ competenciaBr(mes) }}</option></select></label>
        <div v-if="dados.periodo === 'mes'" class="adm-acoes">
          <button class="adm-linha" type="button" :disabled="!dados.mesAnterior" @click="mudar({ mes: dados.mesAnterior ?? undefined })">Anterior</button>
          <button class="adm-linha" type="button" :disabled="!dados.mesProximo" @click="mudar({ mes: dados.mesProximo ?? undefined })">Próximo</button>
        </div>
      </form>

      <div v-if="aba === 'resumo' || aba === 'caderno'" class="adm-kpis">
        <RouterLink v-for="kpi in kpis" :key="kpi.nome" :to="{ query: { ...rota.query, aba: 'caderno', categoria: kpi.categoria } }" :title="kpi.dica">
          <span>{{ kpi.nome }}</span>
          <strong :class="{ negativo: kpi.valor < 0 }">{{ kpi.quantidade ? numero(kpi.valor, 2) : moeda(kpi.valor) }}</strong>
          <span v-if="kpi.anterior !== undefined">mês anterior {{ moeda(kpi.anterior) }}</span>
        </RouterLink>
      </div>

      <template v-if="aba === 'resumo'">
        <section v-if="dados.periodo === 'mes'" class="adm-cartao">
          <h2>Meta do mês</h2>
          <p>{{ moeda(dados.resumo.receita) }} de {{ moeda(dados.meta.valor) }} · {{ numero(dados.meta.percentual) }}% {{ dados.meta.batida ? "· meta batida" : "" }}</p>
          <div class="adm-barra"><i :style="{ width: `${Math.min(100, dados.meta.percentual)}%` }"></i></div>
          <p class="adm-discreto">Projeção até o fim do mês {{ moeda(dados.meta.projecao) }} · meta do mês anterior {{ moeda(dados.meta.anterior) }}</p>
          <form class="adm-form" @submit.prevent="salvarMeta">
            <label>Nova meta (R$)<input v-model.number="meta" type="number" min="0" step="0.01" required /></label>
            <button class="adm-linha" :disabled="estado.agindo">Salvar meta</button>
          </form>
        </section>

        <section>
          <h2>{{ dados.periodo === "geral" ? "Todos os anos" : `Ano ${dados.ano}` }}</h2>
          <div class="adm-tabela">
            <table>
              <thead><tr><th>Período</th><th class="barras">Receita e despesa</th><th class="valor">Receita</th><th class="valor">Despesa</th><th class="valor">Lucro</th></tr></thead>
              <tbody>
                <tr v-for="item in dados.historico" :key="item.competencia">
                  <td>{{ competenciaBr(item.competencia) }}</td>
                  <td class="barras"><div class="adm-barra"><i :style="{ width: largura(item.receita) }"></i></div><div class="adm-barra despesa"><i :style="{ width: largura(despesa(item)) }"></i></div></td>
                  <td class="valor">{{ moeda(item.receita) }}</td><td class="valor">{{ moeda(despesa(item)) }}</td>
                  <td class="valor" :class="{ negativo: item.lucro < 0 }">{{ moeda(item.lucro) }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </section>

        <section>
          <h2>Referência de insumos</h2>
          <p>PLA: média {{ moeda(dados.filamento.mediaPla) }}/kg, mediana {{ moeda(dados.filamento.medianaPla) }}/kg · PETG: média {{ moeda(dados.filamento.mediaPetg) }}/kg, mediana {{ moeda(dados.filamento.medianaPetg) }}/kg</p>
          <p v-if="!dados.referencias.length" class="adm-vazio">Nenhuma compra de insumo no período.</p>
          <div v-else class="adm-tabela">
            <table>
              <thead><tr><th>Grupo</th><th>Item</th><th class="valor">Média</th><th class="valor">Mediana</th><th class="valor">Total</th></tr></thead>
              <tbody><tr v-for="item in dados.referencias" :key="item.grupo + item.nome"><td>{{ item.grupo }}</td><td>{{ item.nome }}</td><td class="valor">{{ moeda(item.media) }}/{{ item.unidade }}</td><td class="valor">{{ moeda(item.mediana) }}</td><td class="valor">{{ moeda(item.valor) }}</td></tr></tbody>
            </table>
          </div>
        </section>
      </template>

      <template v-else-if="aba === 'caderno'">
        <form class="adm-form" @submit.prevent="mudar({ q: busca || undefined })">
          <label>Buscar<input v-model="busca" type="search" placeholder="Descrição, tipo ou link" /></label>
          <label>Categoria<select :value="rota.query.categoria ?? ''" @change="mudar({ categoria: valorDe($event) || undefined })"><option value="">Todas</option><option v-for="item in dados.categorias" :key="item.id" :value="item.id">{{ item.titulo }}</option></select></label>
          <label>Ordem<select :value="rota.query.ordem ?? 'data'" @change="mudar({ ordem: valorDe($event) })"><option value="data">Mais recentes</option><option value="dataAsc">Mais antigos</option><option value="valor">Maior valor</option></select></label>
          <button class="adm-linha">Filtrar</button>
          <button class="adm-linha" type="button" :disabled="estado.agindo" @click="baixarCsv">Baixar CSV</button>
        </form>
        <AdminLancar titulo="Compra rápida de insumo" botao="Registrar compra" :mes="dados.mes" :ocupado="estado.agindo" :tipos="dados.tiposInsumo" com-tipo :enviar="comprar" />
        <AdminCaderno :lancamentos="dados.caderno" :categorias="dados.categorias" :ocupado="estado.agindo" @estornar="estornar" />
      </template>

      <template v-else-if="aba === 'lancar'">
        <AdminLancar titulo="Venda de balcão" botao="Lançar venda" :mes="dados.mes" :ocupado="estado.agindo" com-data :enviar="(corpo) => lancar('balcao', corpo, 'Receita de balcão lançada.')" />
        <AdminLancar titulo="Novo lançamento" botao="Salvar lançamento" :mes="dados.mes" :ocupado="estado.agindo" :categorias="dados.categorias" :tipos="dados.tiposInsumo" com-categoria com-tipo com-data com-link :enviar="(corpo) => lancar('lancamentos', corpo, 'Lançamento salvo.')" />
      </template>

      <template v-else>
        <div class="adm-kpis"><div><strong>{{ moeda(dados.aPagar) }}</strong><span>a pagar</span></div><div><strong>{{ moeda(dados.aReceber) }}</strong><span>a receber</span></div></div>
        <form class="adm-cartao" @submit.prevent="criarConta">
          <h2>Nova conta</h2>
          <div class="adm-form">
            <label>Tipo<select v-model="conta.tipo"><option value="pagar">A pagar</option><option value="receber">A receber</option></select></label>
            <label>Descrição<input v-model="conta.descricao" required /></label>
            <label>Valor (R$)<input v-model.number="conta.valor" type="number" min="0.01" step="0.01" required /></label>
            <label>Vencimento<input v-model="conta.vencimento" type="date" required /></label>
          </div>
          <button class="adm-botao" :disabled="estado.agindo">Registrar conta</button>
        </form>
        <p v-if="!dados.contas.length" class="adm-vazio">Nenhuma conta registrada.</p>
        <article v-for="item in dados.contas" :key="item.id" class="adm-cartao adm-topo">
          <div><strong>{{ item.descricao }}</strong><p class="adm-discreto">{{ item.tipo === "receber" ? "A receber" : "A pagar" }} · vence {{ dataCurta(item.vencimento) }} · {{ moeda(item.valor) }}</p></div>
          <span v-if="item.baixada" class="adm-selo" data-tom="mudo">baixada</span>
          <button v-else class="adm-linha" :disabled="estado.agindo" @click="baixarConta(item.id)">Dar baixa</button>
        </article>
      </template>
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { competenciaBr, dataCurta, hojeIso, moeda, numero } from "../../shared/formato";
import AdminCaderno from "./AdminCaderno.vue";
import AdminLancar from "./AdminLancar.vue";
import AdminQuadro from "./AdminQuadro.vue";
import { useAbasFinanceiro, type Categoria, type Lancamento, type Resumo } from "./financeiro";
import { useAdmin } from "./useAdmin";

interface Financeiro {
  periodo: string; ano: string; mes: string; mesAnterior: string | null; mesProximo: string | null; anos: string[]; meses: string[];
  resumo: Resumo; resumoAnterior: Resumo | null; historico: Resumo[]; aPagar: number; aReceber: number;
  meta: { valor: number; anterior: number; percentual: number; projecao: number; batida: boolean };
  filamento: { mediaPla: number; medianaPla: number; mediaPetg: number; medianaPetg: number };
  referencias: { grupo: string; nome: string; unidade: string; media: number; mediana: number; valor: number }[];
  caderno: Lancamento[];
  contas: { id: string; tipo: string; descricao: string; valor: number; vencimento: string; baixada: boolean }[];
  categorias: Categoria[]; tiposInsumo: string[];
}

const BASE = "/api/admin/financeiro";
const FILTROS = ["periodo", "ano", "mes", "categoria", "q", "ordem"];
const rota = useRoute();
const router = useRouter();
const { estado, ler, enviar, baixar } = useAdmin();
const { aba, abas } = useAbasFinanceiro();
const dados = ref<Financeiro | null>(null);
const busca = ref(String(rota.query.q ?? ""));
const meta = ref(0);
const conta = reactive(contaVazia());

const kpis = computed(() => {
  const atual = dados.value!.resumo;
  const anterior = dados.value!.resumoAnterior;
  return [
    { nome: "Receita", valor: atual.receita, anterior: anterior?.receita, categoria: "receita", dica: "Soma das vendas no período." },
    { nome: "Operacional", valor: atual.resultadoOperacional, anterior: anterior?.resultadoOperacional, dica: "Receita menos filamento, outros insumos e energia. Não desconta gastos fixos nem investimento." },
    { nome: "Caixa", valor: atual.resultadoCaixa, anterior: anterior?.resultadoCaixa, categoria: "investimento", dica: "Receita menos operação, gastos fixos e investimentos em patrimônio." },
    { nome: "Lucro", valor: atual.lucro, anterior: anterior?.lucro, dica: "Receita menos operação e gastos fixos. Investimentos ficam de fora." },
    { nome: "Gastos fixos", valor: atual.gastosFixos, categoria: "gastoFixo", dica: "Despesas recorrentes do período." },
    { nome: "Filamentos", valor: atual.filamentos, categoria: "filamento", dica: "Compras de filamento lançadas no período." },
    { nome: "Outros insumos", valor: atual.outros, categoria: "outroInsumo", dica: "Embalagens, argolas, tags e demais insumos." },
    { nome: "Energia", valor: atual.energia, categoria: "energia", dica: "Custo de energia no período." },
    { nome: "Investimento", valor: atual.investimento, categoria: "investimento", dica: "Compras de patrimônio e equipamentos." },
    { nome: "Qtd. vendida", valor: atual.quantidade, categoria: "receita", quantidade: true, dica: "Soma das quantidades nas vendas." },
  ];
});
const maiorValor = computed(() => Math.max(1, ...(dados.value?.historico ?? []).flatMap((item) => [item.receita, despesa(item)])));

function contaVazia() {
  return { tipo: "pagar", descricao: "", valor: 0, vencimento: hojeIso() };
}

function valorDe(evento: Event) {
  return (evento.target as HTMLSelectElement).value;
}

function despesa(item: Resumo) {
  return item.despesaOperacional + item.gastosFixos;
}

function largura(valor: number) {
  return `${(Math.max(0, valor) / maiorValor.value) * 100}%`;
}

function filtro() {
  const partes = new URLSearchParams();
  FILTROS.forEach((nome) => rota.query[nome] && partes.set(nome, String(rota.query[nome])));
  return partes;
}

async function mudar(query: Record<string, string | undefined>) {
  await router.push({ query: { ...rota.query, ...query } });
}

async function carregar() {
  const corpo = await ler<Financeiro>(`${BASE}?${filtro()}`);
  if (!corpo) return;
  dados.value = corpo;
  meta.value = corpo.meta.valor;
}

async function salvarMeta() {
  if (await enviar("PUT", `${BASE}/meta`, { competencia: dados.value!.mes, valor: meta.value }, "Meta salva.")) await carregar();
}

async function gravar(caminho: string, corpo: unknown, mensagem: string) {
  const gravou = await enviar("POST", `${BASE}/${caminho}`, corpo, mensagem);
  if (gravou) await carregar();
  return gravou;
}

function lancar(caminho: string, corpo: Record<string, unknown>, mensagem: string) {
  return gravar(caminho, corpo, mensagem);
}

function comprar(corpo: Record<string, unknown>) {
  return gravar("compras", { ...corpo, tipo: corpo.tipoInsumo }, "Compra registrada.");
}

async function estornar(id: string) {
  await gravar(`lancamentos/${id}/estornar`, undefined, "Lançamento estornado.");
}

async function baixarConta(id: string) {
  await gravar(`contas/${id}/baixar`, undefined, "Conta baixada.");
}

async function criarConta() {
  if (await gravar("contas", conta, "Conta registrada.")) Object.assign(conta, contaVazia());
}

async function baixarCsv() {
  await baixar(`${BASE}/csv?${filtro()}`, `financeiro-${dados.value!.periodo === "geral" ? "geral" : dados.value!.mes}.csv`);
}

onMounted(carregar);
watch(() => FILTROS.map((nome) => rota.query[nome]).join("|"), carregar);
</script>

<style scoped>
.negativo { color: #a02c1d; }
.barras { min-width: 160px; }
.barras .adm-barra + .adm-barra { margin-top: 3px; }
.despesa > i { background: #0f6e6e; }
</style>
