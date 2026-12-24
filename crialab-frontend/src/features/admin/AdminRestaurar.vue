<template>
  <button class="adm-linha perigo" type="button" :disabled="ocupado" @click="restaurar">Restaurar carga inicial</button>
</template>

<script setup lang="ts">
import { useRouter } from "vue-router";

const props = defineProps<{ ocupado: boolean; enviar: (metodo: "POST", url: string) => Promise<boolean> }>();
const router = useRouter();

async function restaurar() {
  if (!window.confirm("Isso apaga os dados do banco de desenvolvimento e volta à carga inicial. Continuar?")) return;
  if (await props.enviar("POST", "/api/admin/sistema/restaurar")) await router.push("/conta/sair");
}
</script>
