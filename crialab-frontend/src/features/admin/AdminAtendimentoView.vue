<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header>
        <p class="olho">Administração</p>
        <h1>Atendimento ao cliente</h1>
        <p class="intro">Mensagens do contato, perguntas da vitrine e depoimentos.</p>
      </header>
      <nav class="abas" aria-label="Atendimento">
        <RouterLink :to="{ path: '/admin/atendimento', query: { aba: 'mensagens' } }" custom v-slot="{ href, navigate }">
          <a :href="href" :aria-current="aba === 'mensagens' ? 'page' : undefined" @click="navigate">Mensagens do contato</a>
        </RouterLink>
        <RouterLink :to="{ path: '/admin/atendimento', query: { aba: 'perguntas' } }" custom v-slot="{ href, navigate }">
          <a :href="href" :aria-current="aba === 'perguntas' ? 'page' : undefined" @click="navigate">Perguntas da vitrine</a>
        </RouterLink>
        <RouterLink :to="{ path: '/admin/atendimento', query: { aba: 'depoimentos' } }" custom v-slot="{ href, navigate }">
          <a :href="href" :aria-current="aba === 'depoimentos' ? 'page' : undefined" @click="navigate">Depoimentos</a>
        </RouterLink>
      </nav>
    </template>
  </main>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { lerToken } from "../loja/sessao";

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const aba = computed(() => rota.query.aba === "perguntas" || rota.query.aba === "depoimentos" ? rota.query.aba : "mensagens");

onMounted(() => {
  if (!token.value) {
    void router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
  }
});
</script>

<style scoped>
.miolo { width: min(860px, calc(100% - 2rem)); margin: 0 auto; padding: 1.5rem 0 2.5rem; color: #1b2430; font-family: "Segoe UI", sans-serif; }
.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }
.abas { display: flex; flex-wrap: wrap; gap: 0.4rem; margin-top: 1rem; }
.abas a { display: inline-flex; align-items: center; min-height: 44px; padding: 0 0.9rem; border-radius: 999px; color: #0f6e6e; font-weight: 800; text-decoration: none; }
.abas a[aria-current="page"] { background: #e8772a; color: #fff; }
</style>
