<template>
  <form class="adm-cartao" @submit.prevent="enviarFormulario">
    <h2>{{ titulo }}</h2>
    <div class="adm-form">
      <label>Descrição<input v-model="form.descricao" required /></label>
      <label v-if="comCategoria">Categoria<select v-model="form.categoria"><option v-for="item in categorias" :key="item.id" :value="item.id">{{ item.titulo }}</option></select></label>
      <label v-if="comTipo">Tipo de insumo<input v-model="form.tipoInsumo" :list="idTipos" /></label>
      <datalist :id="idTipos"><option v-for="tipo in tipos" :key="tipo" :value="tipo" /></datalist>
      <label>Quantidade<input v-model.number="form.quantidade" type="number" min="0.01" step="0.01" required /></label>
      <label>Valor total (R$)<input v-model.number="form.valor" type="number" min="0.01" step="0.01" required /></label>
      <label v-if="comData">Data<input v-model="form.data" type="date" required /></label>
      <label>Mês<input v-model="form.competencia" type="month" required /></label>
      <label v-if="comLink">Link<input v-model="form.link" type="url" placeholder="https://" /></label>
    </div>
    <button class="adm-botao" :disabled="ocupado">{{ botao }}</button>
  </form>
</template>

<script setup lang="ts">
import { reactive, useId, watch } from "vue";
import { hojeIso } from "../../shared/formato";
import type { Categoria } from "./financeiro";

const props = withDefaults(
  defineProps<{
    titulo: string; botao: string; mes: string; ocupado: boolean; enviar: (corpo: Record<string, unknown>) => Promise<boolean>;
    categorias?: Categoria[]; tipos?: string[]; categoria?: string; comCategoria?: boolean; comTipo?: boolean; comData?: boolean; comLink?: boolean;
  }>(),
  { categorias: () => [], tipos: () => [], categoria: "gastoFixo" },
);
const idTipos = useId();
const form = reactive(vazio());

function vazio() {
  return { descricao: "", categoria: props.categoria, tipoInsumo: "", quantidade: 1, valor: 0, data: hojeIso(), competencia: props.mes, link: "" };
}

async function enviarFormulario() {
  if (await props.enviar({ ...form })) Object.assign(form, vazio());
}

watch(() => props.mes, (mes) => {
  form.competencia = mes;
});
</script>
