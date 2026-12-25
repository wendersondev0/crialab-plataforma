<template>
  <PortaConta titulo="Crie a sua conta" texto="Leva um minuto e serve para comprar e acompanhar pedidos.">
    <form class="formulario" @submit.prevent="enviar">
      <AvisoErro v-if="erroRede" :texto="erroRede" @tentar="enviar" />
      <ul v-if="erros.length" class="aviso-erro" role="alert">
        <li v-for="erro in erros" :key="erro">{{ erro }}</li>
      </ul>
      <label class="campo">
        Nome completo
        <input v-model="nomeCompleto" type="text" required autocomplete="name" />
      </label>
      <label class="campo">
        E-mail
        <input v-model="email" type="email" required autocomplete="username" />
      </label>
      <CampoSenha v-model="senha" rotulo="Senha" autocomplete="new-password" />
      <CampoSenha v-model="confirmarSenha" rotulo="Repita a senha" autocomplete="new-password" />
      <button class="botao" type="submit" :disabled="enviando">{{ enviando ? "Criando..." : "Criar conta" }}</button>
    </form>
    <p>Já tem conta? <RouterLink :to="{ path: '/conta/entrar', query: rota.query }">Entrar</RouterLink></p>
  </PortaConta>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import AvisoErro from "./AvisoErro.vue";
import CampoSenha from "./CampoSenha.vue";
import PortaConta from "./PortaConta.vue";
import { useFavoritos } from "./favoritos";
import { destinoLocal, gravarToken } from "./sessao";

const rota = useRoute();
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
    await router.push(destinoLocal(rota.query.returnUrl, "/conta"));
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
