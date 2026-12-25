<template>
  <div class="miolo">
    <AvisoErro v-if="erro" :texto="erro" @tentar="sair" />
    <p v-else role="status">Saindo da conta...</p>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { useRouter } from "vue-router";
import AvisoErro from "./AvisoErro.vue";
import { lerToken, limparToken } from "./sessao";

const router = useRouter();
const erro = ref("");

async function sair() {
  if (!lerToken()) {
    await router.replace("/");
    return;
  }
  erro.value = "";
  try {
    const resposta = await fetch("/api/conta/sair", {
      method: "POST",
      credentials: "include",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok && resposta.status !== 204) throw new Error("sair");
    limparToken();
    await router.replace("/");
  } catch {
    erro.value = "Não foi possível sair.";
  }
}

onMounted(() => void sair());
</script>
