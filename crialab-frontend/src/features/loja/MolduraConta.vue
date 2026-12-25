<template>
  <div class="miolo conta">
    <nav aria-label="Minha conta">
      <RouterLink v-for="item in ITENS" :key="item.para" :to="item.para" :aria-current="rota.path === item.para ? 'page' : undefined">
        <component :is="item.icone" :size="20" aria-hidden="true" />{{ item.nome }}
      </RouterLink>
      <RouterLink to="/conta/sair"><LogOut :size="20" aria-hidden="true" />Sair</RouterLink>
    </nav>
    <div class="corpo">
      <header class="cabeca-pagina">
        <h1>{{ titulo }}</h1>
        <p class="discreto">{{ texto }}</p>
      </header>
      <slot />
    </div>
  </div>
</template>

<script setup lang="ts">
import { RouterLink, useRoute } from "vue-router";
import { FileText, Heart, LogOut, MessageCircleQuestionMark, Package, UserRound } from "@lucide/vue";

defineProps<{ titulo: string; texto: string }>();

const ITENS = [
  { nome: "Pedidos", para: "/conta/pedidos", icone: Package },
  { nome: "Orçamentos", para: "/conta/orcamentos", icone: FileText },
  { nome: "Favoritos", para: "/conta/favoritos", icone: Heart },
  { nome: "Perguntas", para: "/conta/perguntas", icone: MessageCircleQuestionMark },
  { nome: "Meus dados", para: "/conta", icone: UserRound },
];
const rota = useRoute();
</script>

<style scoped>
.conta {
  display: grid;
  gap: 1.5rem;
}

.corpo {
  min-width: 0;
}

nav {
  display: flex;
  gap: 0.25rem;
  margin: 0 -1rem;
  padding: 0 1rem 0.25rem;
  overflow-x: auto;
  scrollbar-width: none;
}

nav a {
  display: flex;
  flex: none;
  gap: 0.6rem;
  align-items: center;
  min-height: 46px;
  padding: 0 0.9rem;
  border-radius: var(--raio-campo);
  color: var(--tinta);
  font-weight: 550;
  text-decoration: none;
}

nav a:hover {
  background: var(--fundo-suave);
}

nav a[aria-current="page"] {
  background: var(--laranja-claro);
  color: #8a3606;
  font-weight: 650;
}

@media (min-width: 900px) {
  .conta {
    grid-template-columns: 220px minmax(0, 1fr);
    gap: 3rem;
    align-items: start;
  }

  nav {
    position: sticky;
    top: 96px;
    flex-direction: column;
    margin: 0;
    padding: 0;
  }
}
</style>
