<template>
  <main class="adm">
    <header>
      <p class="adm-olho">Administração</p>
      <h1>{{ titulo }}</h1>
      <p class="adm-discreto">{{ intro }}</p>
    </header>
    <nav v-if="abas.length" class="adm-abas" :aria-label="titulo">
      <RouterLink v-for="aba in abas" :key="aba.nome" v-slot="{ href, navigate }" :to="aba.para" custom>
        <a :href="href" :aria-current="aba.ativa ? 'page' : undefined" @click="navigate">{{ aba.nome }}</a>
      </RouterLink>
    </nav>
    <p v-if="estado.semAcesso" class="adm-aviso" role="alert">Você não tem acesso a esta área. <RouterLink :to="{ path: '/conta/entrar', query: { returnUrl: $route.fullPath } }">Entrar com outra conta</RouterLink></p>
    <template v-else>
      <p v-if="estado.ok" class="adm-ok" role="status">{{ estado.ok }}</p>
      <ul v-if="estado.erros.length" class="adm-aviso" role="alert">
        <li v-for="erro in estado.erros" :key="erro">{{ erro }}</li>
      </ul>
      <p v-if="estado.carregando && !estado.pronto">Carregando...</p>
      <button v-else-if="!estado.pronto" type="button" class="adm-linha" @click="$emit('recarregar')">Tentar de novo</button>
      <slot v-else />
    </template>
  </main>
</template>

<script setup lang="ts">
import { RouterLink, type RouteLocationRaw } from "vue-router";
import type { EstadoAdmin } from "./useAdmin";
import "./admin.css";

export interface AbaAdmin {
  nome: string;
  para: RouteLocationRaw;
  ativa: boolean;
}

withDefaults(defineProps<{ titulo: string; intro: string; estado: EstadoAdmin; abas?: AbaAdmin[] }>(), { abas: () => [] });
defineEmits<{ recarregar: [] }>();
</script>
