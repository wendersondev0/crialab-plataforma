<template>
  <main class="miolo">
    <p v-if="erro" class="aviso" role="alert">
      {{ erro }}
      <button type="button" @click="sair">Tentar de novo</button>
    </p>
    <p v-else>Saindo da conta...</p>
  </main>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { useRouter } from "vue-router";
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

<style scoped>
.miolo {
  width: min(420px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.5rem 0 2.5rem;
  color: #1b2430;
  font-family: "Segoe UI", sans-serif;
}

.aviso {
  color: #9b2c2c;
}

button {
  display: block;
  min-height: 44px;
  margin-top: 0.5rem;
  border: 0;
  border-radius: 999px;
  background: #e8772a;
  color: #fff;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}
</style>
