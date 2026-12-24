<template>
  <div class="loja">
    <header class="topo">
      <RouterLink class="marca" to="/">Cria Lab DM</RouterLink>
      <p class="atalho">Erro</p>
    </header>
    <main class="miolo">
      <h1>Erro.</h1>
      <h2>Ocorreu um erro ao processar sua solicitação.</h2>
      <p v-if="id">
        <strong>ID da solicitação:</strong> <code>{{ id }}</code>
      </p>
      <p v-else-if="falha" class="aviso" role="alert">
        Não foi possível obter o identificador da solicitação.
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <h3>Modo de desenvolvimento</h3>
      <p>Trocar para o ambiente <strong>Development</strong> mostra informações detalhadas sobre o erro que ocorreu.</p>
      <p>
        <strong>O ambiente Development não deve ficar ligado em aplicações publicadas.</strong>
        Ele pode exibir informações sensíveis das exceções para quem usa o site.
        Para depurar localmente, defina a variável de ambiente <strong>ASPNETCORE_ENVIRONMENT</strong> como <strong>Development</strong> e reinicie a aplicação.
      </p>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { RouterLink } from "vue-router";
import { requisitar } from "../../shared/http";

const id = ref("");
const falha = ref(false);

async function carregar() {
  falha.value = false;
  id.value = "";
  try {
    const resposta = await requisitar("/api/loja/erro");
    if (!resposta.ok) throw new Error("erro");
    const corpo = (await resposta.json()) as { id?: string | null };
    id.value = corpo.id ?? "";
  } catch {
    falha.value = true;
  }
}

void carregar();
</script>

<style scoped>
.loja {
  min-height: 100vh;
  color: #1b2430;
  background: #f7f4ee;
  font-family: "Segoe UI", sans-serif;
}

.topo {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem 1rem;
  align-items: center;
  justify-content: space-between;
  padding: 0.85rem 1rem;
  background: #e8772a;
  color: #fff;
}

.marca,
.atalho {
  margin: 0;
  color: #fff;
  font-weight: 800;
  text-decoration: none;
}

.miolo {
  width: min(1120px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.25rem 0 2.5rem;
}

h1,
h2 {
  color: #9b2c2c;
}

p {
  max-width: 42rem;
  color: #5c6b7a;
}

code {
  color: #1b2430;
}

button {
  min-height: 44px;
  margin-left: 0.75rem;
  padding: 0.4rem 0.8rem;
  border: 0;
  border-radius: 999px;
  background: #e8772a;
  color: #fff;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.aviso {
  color: #9b2c2c;
  font-weight: 700;
}
</style>
