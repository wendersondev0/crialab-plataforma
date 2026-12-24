<template>
  <div>
    <header class="topo">
      <div class="faixa">
        <button class="hamburguer" type="button" aria-label="Abrir menu" :aria-expanded="gaveta" aria-controls="menu-admin" @click="gaveta = true">Menu</button>
        <RouterLink class="marca" to="/admin"><img :src="LOGO" alt="Cria Lab DM" /></RouterLink>
        <span class="selo">Administração</span>
        <RouterLink class="ver-loja" to="/">Ver loja</RouterLink>
      </div>
      <nav class="menu" aria-label="Administração">
        <RouterLink v-for="item in MENU" :key="item.para" :to="item.para" :class="{ ativo: ativo(item) }">{{ item.nome }}</RouterLink>
      </nav>
    </header>
    <div v-if="gaveta" class="gaveta" @keydown.esc="gaveta = false">
      <button class="fundo" type="button" aria-label="Fechar menu" @click="gaveta = false"></button>
      <aside id="menu-admin" role="dialog" aria-modal="true" aria-label="Menu da administração">
        <div class="cabeca"><strong>Administração</strong><button type="button" @click="gaveta = false">Fechar</button></div>
        <RouterLink v-for="item in MENU" :key="item.para" :to="item.para" :class="{ ativo: ativo(item) }">{{ item.nome }}</RouterLink>
        <RouterLink to="/">Ver loja</RouterLink>
      </aside>
    </div>
    <RouterView />
  </div>
</template>

<script setup lang="ts">
import { ref, watch } from "vue";
import { RouterLink, RouterView, useRoute } from "vue-router";

interface ItemMenu { nome: string; para: string; tambem?: string[] }

const LOGO = "/marca/logo-colorida.png";
const MENU: ItemMenu[] = [
  { nome: "Painel", para: "/admin" },
  { nome: "Produtos", para: "/admin/produtos" },
  { nome: "Pedidos", para: "/admin/pedidos", tambem: ["/admin/os", "/admin/orcamentos", "/admin/fiscal"] },
  { nome: "Marketing", para: "/admin/marketing" },
  { nome: "Atendimento", para: "/admin/atendimento" },
  { nome: "Patrimônio", para: "/admin/patrimonio" },
  { nome: "Financeiro", para: "/admin/financeiro", tambem: ["/admin/mes", "/admin/energia", "/admin/conciliacao"] },
  { nome: "Sistema", para: "/admin/sistema" },
  { nome: "Usuários", para: "/admin/usuarios", tambem: ["/admin/papeis"] },
  { nome: "Impressão", para: "/admin/impressao" },
];

const rota = useRoute();
const gaveta = ref(false);

function ativo(item: ItemMenu) {
  if (item.para === "/admin") return rota.path === "/admin";
  return [item.para, ...(item.tambem ?? [])].some((caminho) => rota.path === caminho || rota.path.startsWith(`${caminho}/`));
}

watch(() => rota.fullPath, () => {
  gaveta.value = false;
});
</script>

<style scoped>
.topo { position: sticky; top: 0; z-index: 20; background: #b8500e; color: #fff; font-family: "Segoe UI", sans-serif; }
.faixa, .menu { width: min(1120px, calc(100% - 2rem)); margin: 0 auto; }
.faixa { display: flex; align-items: center; gap: 0.75rem; min-height: 64px; }
.marca img { display: block; height: 44px; padding: 4px; border-radius: 12px; background: #fff; box-sizing: border-box; }
.selo { padding: 0.2rem 0.7rem; border-radius: 999px; background: #fff; color: #8a3a08; font-weight: 800; }
.ver-loja { margin-left: auto; white-space: nowrap; }
.topo a, .hamburguer { display: inline-flex; align-items: center; min-height: 44px; color: #fff; font: inherit; font-weight: 700; text-decoration: none; }
.menu { display: flex; flex-wrap: wrap; gap: 0.25rem; padding-bottom: 0.5rem; }
.menu a { flex: none; padding: 0 0.8rem; border-radius: 999px; }
.menu a.ativo { background: #fff; color: #8a3a08; }
.hamburguer { display: none; padding: 0 0.8rem; border: 1px solid #fff; border-radius: 999px; background: transparent; cursor: pointer; }
.gaveta { position: fixed; inset: 0; z-index: 30; font-family: "Segoe UI", sans-serif; }
.fundo { position: absolute; inset: 0; width: 100%; border: 0; background: rgb(0 0 0 / 45%); }
.gaveta aside { position: relative; width: min(300px, 85vw); height: 100%; padding: 1rem; overflow-y: auto; background: #fff; box-sizing: border-box; }
.gaveta aside a { display: flex; align-items: center; min-height: 44px; padding: 0 0.8rem; border-radius: 12px; color: #1b2430; font-weight: 700; text-decoration: none; }
.gaveta aside a.ativo { background: #fdeee2; color: #8a3a08; }
.cabeca { display: flex; align-items: center; justify-content: space-between; }
.cabeca button { min-height: 44px; border: 0; background: transparent; font: inherit; font-weight: 700; cursor: pointer; }
:is(a, button):focus-visible { outline: 3px solid #0f6e6e; outline-offset: 2px; }
@media (max-width: 760px) {
  .menu { display: none; }
  .hamburguer { display: inline-flex; }
  .faixa { flex-wrap: wrap; gap: 0.4rem 0.6rem; padding: 0.4rem 0; }
}
</style>
