<template>
  <main class="miolo">
    <section class="cartao">
      <h1>Entrar</h1>
      <p class="intro">Acesse pedidos, orçamentos e favoritos.</p>
      <p v-if="erroRede" class="aviso" role="alert">
        {{ erroRede }}
        <button type="button" @click="enviar">Tentar de novo</button>
      </p>
      <ul v-if="erros.length" class="erros" role="alert">
        <li v-for="erro in erros" :key="erro">{{ erro }}</li>
      </ul>
      <form @submit.prevent="enviar">
        <label>
          E-mail
          <input v-model="email" type="email" required autocomplete="username" />
        </label>
        <label>
          Senha
          <input v-model="senha" type="password" required autocomplete="current-password" />
        </label>
        <label class="lembrar">
          <input v-model="lembrar" type="checkbox" />
          Lembrar de mim
        </label>
        <button class="botao" type="submit" :disabled="enviando">{{ enviando ? "Entrando..." : "Entrar" }}</button>
      </form>
      <p class="troca">Ainda não tem conta? <RouterLink to="/conta/cadastrar">Cadastre-se</RouterLink></p>
    </section>
  </main>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { useFavoritos } from "./favoritos";
import { destinoLocal, gravarToken } from "./sessao";

const rota = useRoute();
const router = useRouter();
const favoritos = useFavoritos();
const email = ref("");
const senha = ref("");
const lembrar = ref(false);
const enviando = ref(false);
const erroRede = ref("");
const erros = ref<string[]>([]);

async function enviar() {
  erroRede.value = "";
  erros.value = [];
  enviando.value = true;
  try {
    const resposta = await fetch("/api/conta/entrar", {
      method: "POST",
      credentials: "include",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ email: email.value, senha: senha.value }),
    });
    if (!resposta.ok) {
      erros.value = await lerErros(resposta);
      if (!erros.value.length) erroRede.value = "Não foi possível entrar.";
      return;
    }
    const corpo = (await resposta.json()) as { accessToken?: string };
    if (!corpo.accessToken) {
      erroRede.value = "Não foi possível entrar.";
      return;
    }
    gravarToken(corpo.accessToken, lembrar.value);
    await favoritos.mesclarAnonimos();
    await router.push(destinoLocal(rota.query.returnUrl, "/"));
  } catch {
    erroRede.value = "Não foi possível entrar.";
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

input[type="email"],
input[type="password"] {
  min-height: 44px;
  padding: 0.55rem 0.75rem;
  border: 1px solid #eadfce;
  border-radius: 12px;
  font: inherit;
}

.lembrar {
  display: flex;
  grid-auto-flow: column;
  gap: 0.5rem;
  align-items: center;
  justify-content: start;
}

.lembrar input {
  width: 1.1rem;
  height: 1.1rem;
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
