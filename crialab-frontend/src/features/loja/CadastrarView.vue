<template>
  <main class="miolo">
    <section class="cartao">
      <h1>Criar conta</h1>
      <p class="intro">Cadastro rápido para comprar e acompanhar pedidos.</p>
      <p v-if="erroRede" class="aviso" role="alert">
        {{ erroRede }}
        <button type="button" @click="enviar">Tentar de novo</button>
      </p>
      <ul v-if="erros.length" class="erros" role="alert">
        <li v-for="erro in erros" :key="erro">{{ erro }}</li>
      </ul>
      <form @submit.prevent="enviar">
        <label>
          Nome completo
          <input v-model="nomeCompleto" type="text" required autocomplete="name" />
        </label>
        <label>
          E-mail
          <input v-model="email" type="email" required autocomplete="username" />
        </label>
        <label>
          Senha
          <input v-model="senha" type="password" required autocomplete="new-password" />
        </label>
        <label>
          Confirmar senha
          <input v-model="confirmarSenha" type="password" required autocomplete="new-password" />
        </label>
        <button class="botao" type="submit" :disabled="enviando">{{ enviando ? "Criando..." : "Criar conta" }}</button>
      </form>
      <p class="troca">Já tem conta? <RouterLink to="/conta/entrar">Entrar</RouterLink></p>
    </section>
  </main>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import { useFavoritos } from "./favoritos";
import { gravarToken } from "./sessao";

const router = useRouter();
const favoritos = useFavoritos();
const nomeCompleto = ref("");
const email = ref("");
const senha = ref("");
const confirmarSenha = ref("");
const enviando = ref(false);
const erroRede = ref("");
const erros = ref<string[]>([]);

async function enviar() {
  erroRede.value = "";
  erros.value = [];
  enviando.value = true;
  try {
    const resposta = await fetch("/api/conta/cadastrar", {
      method: "POST",
      credentials: "include",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        nomeCompleto: nomeCompleto.value,
        email: email.value,
        telefone: null,
        senha: senha.value,
        confirmarSenha: confirmarSenha.value,
      }),
    });
    if (!resposta.ok) {
      erros.value = await lerErros(resposta);
      if (!erros.value.length) erroRede.value = "Não foi possível criar a conta.";
      return;
    }
    const corpo = (await resposta.json()) as { accessToken?: string };
    if (!corpo.accessToken) {
      erroRede.value = "Não foi possível criar a conta.";
      return;
    }
    gravarToken(corpo.accessToken, false);
    await favoritos.mesclarAnonimos();
    await router.push("/conta");
  } catch {
    erroRede.value = "Não foi possível criar a conta.";
  } finally {
    enviando.value = false;
  }
}

async function lerErros(resposta: Response) {
  try {
    const corpo = (await resposta.json()) as { erros?: string[] };
    return (corpo.erros ?? []).filter((erro) => erro.trim());
  } catch {
    return [];
  }
}
</script>

<style scoped>
.miolo {
  width: min(420px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.5rem 0 2.5rem;
  color: #1b2430;
  font-family: "Segoe UI", sans-serif;
}

.cartao {
  padding: 1.25rem;
  border-radius: 18px;
  background: #fff;
}

h1 {
  margin: 0;
  font-size: 1.8rem;
}

.intro,
.troca {
  color: #5c6b7a;
}

form {
  display: grid;
  gap: 0.85rem;
}

label {
  display: grid;
  gap: 0.35rem;
  font-weight: 700;
}

input {
  min-height: 44px;
  padding: 0.55rem 0.75rem;
  border: 1px solid #eadfce;
  border-radius: 12px;
  font: inherit;
}

.botao,
.aviso button {
  min-height: 44px;
  border: 0;
  border-radius: 999px;
  background: #e8772a;
  color: #fff;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.botao:disabled {
  opacity: 0.7;
  cursor: wait;
}

.aviso,
.erros {
  color: #9b2c2c;
}

.erros {
  margin: 0;
  padding-left: 1.1rem;
}

.aviso button {
  display: block;
  margin-top: 0.5rem;
}

.troca a {
  color: #0f6e6e;
  font-weight: 800;
}
</style>
