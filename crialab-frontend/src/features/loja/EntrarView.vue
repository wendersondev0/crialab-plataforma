<template>
  <PortaConta titulo="Que bom ter você aqui" texto="Entre para ver pedidos, orçamentos e favoritos.">
    <form class="formulario" @submit.prevent="enviar">
      <AvisoErro v-if="erroRede" :texto="erroRede" @tentar="enviar" />
      <ul v-if="erros.length" class="aviso-erro" role="alert">
        <li v-for="erro in erros" :key="erro">{{ erro }}</li>
      </ul>
      <label class="campo">
        E-mail
        <input v-model="email" type="email" required autocomplete="username" />
      </label>
      <CampoSenha v-model="senha" rotulo="Senha" autocomplete="current-password" />
      <label class="marcar"><input v-model="lembrar" type="checkbox" /> Continuar conectado neste aparelho</label>
      <button class="botao" type="submit" :disabled="enviando">{{ enviando ? "Entrando..." : "Entrar" }}</button>
    </form>
    <p>Ainda não tem conta? <RouterLink :to="{ path: '/conta/cadastrar', query: rota.query }">Criar conta</RouterLink></p>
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
