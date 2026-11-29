<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Minha conta</p>
          <h1>{{ nomeExibido }}</h1>
          <p class="intro">Nome, contato e endereços usados nas compras.</p>
        </div>
        <RouterLink class="linha" to="/conta/sair">Sair</RouterLink>
      </header>

      <p v-if="carregando">Carregando os dados...</p>
      <p v-else-if="erroRede && !dados" class="aviso" role="alert">
        {{ erroRede }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <form v-else class="cartao" @submit.prevent="salvar">
        <h2>Dados pessoais</h2>
        <p class="intro">Atualize nome, telefone e documento da conta.</p>
        <p v-if="ok" class="ok" role="status">{{ ok }}</p>
        <p v-if="erroRede" class="aviso" role="alert">
          {{ erroRede }}
          <button type="button" @click="salvar">Tentar de novo</button>
        </p>
        <ul v-if="erros.length" class="erros" role="alert">
          <li v-for="erro in erros" :key="erro">{{ erro }}</li>
        </ul>
        <label>
          Nome
          <input v-model="nomeCompleto" type="text" autocomplete="name" />
        </label>
        <label>
          E-mail
          <input :value="email" type="email" disabled />
        </label>
        <label>
          Telefone
          <input v-model="telefone" type="tel" autocomplete="tel" />
        </label>
        <label>
          Documento
          <input v-model="documento" type="text" />
        </label>
        <button class="botao" type="submit" :disabled="salvando">{{ salvando ? "Salvando..." : "Salvar dados" }}</button>
      </form>
    </template>
  </main>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import { lerToken } from "./sessao";

const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const salvando = ref(false);
const erroRede = ref("");
const erros = ref<string[]>([]);
const ok = ref("");
const dados = ref(false);
const nomeCompleto = ref("");
const email = ref("");
const telefone = ref("");
const documento = ref("");
const nomeExibido = computed(() => nomeCompleto.value.trim() || "Cliente");

async function carregar() {
  erroRede.value = "";
  carregando.value = true;
  try {
    const resposta = await fetch("/api/conta/eu", { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: "/conta" } });
      return;
    }
    if (!resposta.ok) throw new Error("eu");
    const corpo = (await resposta.json()) as {
      nomeCompleto?: string | null;
      email?: string | null;
      telefoneContato?: string | null;
      documento?: string | null;
    };
    nomeCompleto.value = corpo.nomeCompleto ?? "";
    email.value = corpo.email ?? "";
    telefone.value = corpo.telefoneContato ?? "";
    documento.value = corpo.documento ?? "";
    dados.value = true;
  } catch {
    erroRede.value = "Não foi possível carregar os dados.";
  } finally {
    carregando.value = false;
  }
}

async function salvar() {
  ok.value = "";
  erroRede.value = "";
  erros.value = [];
  salvando.value = true;
  try {
    const resposta = await fetch("/api/conta/eu", {
      method: "PUT",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${lerToken()}`,
      },
      body: JSON.stringify({
        nomeCompleto: nomeCompleto.value,
        telefoneContato: telefone.value,
        documento: documento.value,
      }),
    });
    if (!resposta.ok) {
      erros.value = await lerErros(resposta);
      if (!erros.value.length) erroRede.value = "Não foi possível salvar os dados.";
      return;
    }
    const corpo = (await resposta.json()) as {
      nomeCompleto?: string | null;
      telefoneContato?: string | null;
      documento?: string | null;
    };
    nomeCompleto.value = corpo.nomeCompleto ?? "";
    telefone.value = corpo.telefoneContato ?? "";
    documento.value = corpo.documento ?? "";
    ok.value = "Dados salvos.";
    window.dispatchEvent(new Event("crialab-conta-atualizada"));
  } catch {
    erroRede.value = "Não foi possível salvar os dados.";
  } finally {
    salvando.value = false;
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

onMounted(() => {
  if (!token.value) {
    void router.replace({ path: "/conta/entrar", query: { returnUrl: "/conta" } });
    return;
  }
  void carregar();
});
</script>

<style scoped>
.miolo {
  width: min(720px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.5rem 0 2.5rem;
  color: #1b2430;
  font-family: "Segoe UI", sans-serif;
}

.cabeca {
  display: flex;
  flex-wrap: wrap;
  gap: 1rem;
  align-items: start;
  justify-content: space-between;
}

.olho {
  margin: 0;
  color: #c65a12;
  font-weight: 800;
}

h1 {
  margin: 0.15rem 0 0;
}

.intro {
  color: #5c6b7a;
}

.cartao {
  display: grid;
  gap: 0.85rem;
  padding: 1.25rem;
  border-radius: 18px;
  background: #fff;
}

h2 {
  margin: 0;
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

input:disabled {
  background: #f7f4ee;
  color: #5c6b7a;
}

.botao,
.aviso button,
.linha {
  min-height: 44px;
  border: 0;
  border-radius: 999px;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.botao,
.aviso button {
  background: #e8772a;
  color: #fff;
}

.linha {
  display: inline-flex;
  align-items: center;
  padding: 0 1rem;
  background: transparent;
  color: #0f6e6e;
  text-decoration: none;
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

.ok {
  color: #0f6e6e;
  font-weight: 800;
}

.aviso button {
  display: block;
  margin-top: 0.5rem;
}
</style>
