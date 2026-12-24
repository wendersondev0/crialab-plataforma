<template>
  <AdminQuadro titulo="Mês" intro="Caderno de uma competência, com lançamento e estorno." :estado="estado" :abas="abas" @recarregar="carregar">
    <template v-if="dados">
      <form class="adm-form" @submit.prevent="carregar">
        <label>Ano<select v-model="filtro.ano" @change="trocarAno"><option v-for="ano in dados.anos" :key="ano">{{ ano }}</option></select></label>
        <label>Mês<select v-model="filtro.mes" @change="carregar"><option v-for="mes in dados.meses" :key="mes" :value="mes">{{ competenciaBr(mes) }}</option></select></label>
        <label>Categoria<select v-model="filtro.categoria" @change="carregar"><option value="">Todas</option><option v-for="item in dados.categorias" :key="item.id" :value="item.id">{{ item.titulo }}</option></select></label>
        <label>Ordem<select v-model="filtro.ordem" @change="carregar"><option value="data">Data</option><option value="valor">Valor</option><option value="descricao">Descrição</option></select></label>
        <label>Buscar<input v-model="filtro.q" type="search" /></label>
        <button class="adm-linha">Filtrar</button>
      </form>
      <div class="adm-kpis">
        <div><strong>{{ moeda(dados.resumo.receita) }}</strong><span>receita</span></div>
        <div><strong>{{ moeda(dados.resumo.despesaOperacional) }}</strong><span>operação</span></div>
        <div><strong>{{ moeda(dados.resumo.gastosFixos) }}</strong><span>gastos fixos</span></div>
        <div><strong>{{ moeda(dados.resumo.lucro) }}</strong><span>lucro</span></div>
      </div>
      <AdminLancar titulo="Lançar neste mês" botao="Salvar lançamento" categoria="receita" :mes="dados.mes" :ocupado="estado.agindo" :categorias="dados.categorias" :tipos="dados.tiposInsumo" com-categoria com-tipo com-data :enviar="lancar" />
      <AdminCaderno :lancamentos="dados.lancamentos" :categorias="dados.categorias" :ocupado="estado.agindo" @estornar="estornar" />
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { onMounted, reactive, ref } from "vue";
import { competenciaBr, moeda } from "../../shared/formato";
import AdminCaderno from "./AdminCaderno.vue";
import AdminLancar from "./AdminLancar.vue";
import AdminQuadro from "./AdminQuadro.vue";
import { useAbasFinanceiro, type Categoria, type Lancamento, type Resumo } from "./financeiro";
import { useAdmin } from "./useAdmin";

interface Mes { ano: string; mes: string; anos: string[]; meses: string[]; resumo: Resumo; lancamentos: Lancamento[]; categorias: Categoria[]; tiposInsumo: string[] }

const { estado, ler, enviar } = useAdmin();
const { abas } = useAbasFinanceiro();
const dados = ref<Mes | null>(null);
const filtro = reactive({ ano: "", mes: "", categoria: "", ordem: "data", q: "" });

async function carregar() {
  const corpo = await ler<Mes>(`/api/admin/mes?${new URLSearchParams(filtro)}`);
  if (!corpo) return;
  dados.value = corpo;
  filtro.ano = corpo.ano;
  filtro.mes = corpo.mes;
}

async function trocarAno() {
  filtro.mes = "";
  await carregar();
}

async function lancar(corpo: Record<string, unknown>) {
  const gravou = await enviar("POST", "/api/admin/mes/lancamentos", corpo, "Lançamento salvo.");
  if (gravou) await carregar();
  return gravou;
}

async function estornar(id: string) {
  if (await enviar("POST", `/api/admin/financeiro/lancamentos/${id}/estornar`, undefined, "Lançamento estornado.")) await carregar();
}

onMounted(carregar);
</script>
