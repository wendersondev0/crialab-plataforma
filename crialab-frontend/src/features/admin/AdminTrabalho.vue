<template>
  <div class="trabalho">
    <div class="adm-topo">
      <strong>{{ job.titulo }}</strong>
      <span class="adm-selo" :data-tom="tom">{{ rotulo }}</span>
    </div>
    <p class="adm-discreto">{{ job.maquina }} · {{ dataHora(job.inicio) }} até {{ dataHora(job.fim) }}</p>
    <p v-if="job.choque" class="adm-aviso">Choque de horário com outro trabalho desta máquina.</p>
    <template v-if="job.status === 'imprimindo'">
      <div class="adm-barra"><i :style="{ width: `${job.progresso}%` }"></i></div>
      <p class="adm-discreto">{{ job.progresso }}% · {{ job.minutosRestantes === null ? "sem previsão" : `faltam ${job.minutosRestantes} min` }}</p>
    </template>
    <p v-if="job.status === 'concluida'">{{ numero(job.pesoReal) }} g · {{ numero(job.kwh, 2) }} kWh{{ job.motivo ? ` · ${job.motivo}` : "" }}</p>
    <p v-else>Previsto {{ numero(job.pesoPrevisto) }} g</p>
    <template v-if="aberto">
      <div class="adm-acoes">
        <button v-if="job.status !== 'imprimindo'" class="adm-linha" :disabled="ocupado" @click="$emit('status', job.id, 'imprimindo')">Imprimir</button>
        <button v-if="job.status === 'imprimindo'" class="adm-linha" :disabled="ocupado" @click="$emit('status', job.id, 'pausada')">Pausar</button>
        <button v-if="job.status !== 'erro'" class="adm-linha" :disabled="ocupado" @click="$emit('status', job.id, 'erro')">Marcar erro</button>
        <button class="adm-linha perigo" :disabled="ocupado" @click="$emit('status', job.id, 'cancelada')">Cancelar</button>
      </div>
      <details>
        <summary>Concluir</summary>
        <form class="adm-form" @submit.prevent="$emit('concluir', job.id, { ...form })">
          <label>Resultado<select v-model="form.sucesso"><option :value="true">Deu certo</option><option :value="false">Falhou</option></select></label>
          <label>Peso real (g)<input v-model.number="form.peso" type="number" min="0" step="0.1" required /></label>
          <label>kWh<input v-model.number="form.kwh" type="number" min="0" step="0.01" /></label>
          <label v-if="!form.sucesso">Motivo<input v-model="form.motivo" placeholder="Soltou da mesa" /></label>
          <button class="adm-botao" :disabled="ocupado">Concluir</button>
        </form>
      </details>
    </template>
  </div>
</template>

<script lang="ts">
export interface Trabalho {
  id: string; titulo: string; maquinaId: string; maquina: string; pesoPrevisto: number; pesoReal: number; sucesso: boolean | null;
  motivo: string; kwh: number; inicio: string | null; fim: string | null; status: string; choque: boolean; progresso: number; minutosRestantes: number | null;
}
export interface Conclusao { sucesso: boolean; peso: number; kwh: number; motivo: string }
</script>

<script setup lang="ts">
import { computed, reactive } from "vue";
import { dataHora, numero } from "../../shared/formato";

const props = defineProps<{ job: Trabalho; ocupado: boolean }>();
defineEmits<{ status: [id: string, status: string]; concluir: [id: string, corpo: Conclusao] }>();
const form = reactive<Conclusao>({ sucesso: true, peso: props.job.pesoPrevisto, kwh: 0, motivo: "" });
const falhou = computed(() => props.job.status === "concluida" && props.job.sucesso === false);
const aberto = computed(() => props.job.status !== "concluida" && props.job.status !== "cancelada");
const rotulo = computed(() => (props.job.status !== "concluida" ? props.job.status : falhou.value ? "falha" : "sucesso"));
const tom = computed(() => {
  if (falhou.value || props.job.status === "erro") return "alerta";
  return props.job.status === "pausada" || props.job.status === "cancelada" ? "mudo" : undefined;
});
</script>

<style scoped>
.trabalho + .trabalho { margin-top: 0.8rem; padding-top: 0.8rem; border-top: 1px solid #eadfce; }
</style>
