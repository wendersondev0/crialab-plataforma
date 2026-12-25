<template>
  <div class="quantidade" role="group" aria-label="Quantidade">
    <button type="button" aria-label="Diminuir quantidade" :disabled="modelValue <= 1" @click="mudar(modelValue - 1)"><Minus :size="18" aria-hidden="true" /></button>
    <input :value="modelValue" type="number" inputmode="numeric" min="1" :max="maximo" aria-label="Quantidade" @change="digitar" />
    <button type="button" aria-label="Aumentar quantidade" :disabled="modelValue >= maximo" @click="mudar(modelValue + 1)"><Plus :size="18" aria-hidden="true" /></button>
  </div>
</template>

<script setup lang="ts">
import { Minus, Plus } from "@lucide/vue";

const props = defineProps<{ modelValue: number; maximo: number }>();
const emit = defineEmits<{ "update:modelValue": [valor: number] }>();

function limitar(valor: number) {
  return Math.max(1, Math.min(props.maximo, Math.trunc(valor) || 1));
}

function mudar(valor: number) {
  emit("update:modelValue", limitar(valor));
}

function digitar(evento: Event) {
  if (!(evento.target instanceof HTMLInputElement)) return;
  const valor = limitar(Number(evento.target.value));
  evento.target.value = String(valor);
  emit("update:modelValue", valor);
}
</script>

<style scoped>
.quantidade {
  display: inline-grid;
  grid-template-columns: 44px 3rem 44px;
  width: fit-content;
  overflow: hidden;
  border: 1px solid var(--linha-campo);
  border-radius: var(--raio-campo);
}

button {
  display: grid;
  place-items: center;
  min-height: 46px;
  border: 0;
  background: #fff;
  color: var(--tinta);
  cursor: pointer;
}

button:hover:not(:disabled) {
  background: var(--fundo-suave);
}

button:disabled {
  color: #a9b3bd;
  cursor: not-allowed;
}

.quantidade input {
  min-height: 46px !important;
  padding: 0 !important;
  border: 0 !important;
  border-radius: 0 !important;
  text-align: center;
  appearance: textfield;
}

.quantidade input::-webkit-inner-spin-button {
  appearance: none;
}

:is(button, input):focus-visible {
  outline-offset: -3px !important;
}
</style>
