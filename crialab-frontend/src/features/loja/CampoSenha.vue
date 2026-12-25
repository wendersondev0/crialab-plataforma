<template>
  <div class="campo">
    <label :for="id">{{ rotulo }}</label>
    <div class="caixa">
      <input :id="id" v-model="valor" :type="visivel ? 'text' : 'password'" required :autocomplete="autocomplete" />
      <button type="button" :aria-label="visivel ? 'Esconder senha' : 'Mostrar senha'" @click="visivel = !visivel">
        <component :is="visivel ? EyeOff : Eye" :size="20" aria-hidden="true" />
      </button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, useId } from "vue";
import { Eye, EyeOff } from "@lucide/vue";

defineProps<{ rotulo: string; autocomplete: string }>();
const valor = defineModel<string>({ required: true });
const visivel = ref(false);
const id = useId();
</script>

<style scoped>
.caixa {
  position: relative;
}

.caixa input {
  padding-right: 3.2rem;
}

button {
  position: absolute;
  top: 2px;
  right: 2px;
  display: grid;
  place-items: center;
  width: 44px;
  height: 44px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--tinta-suave);
  cursor: pointer;
}
</style>
