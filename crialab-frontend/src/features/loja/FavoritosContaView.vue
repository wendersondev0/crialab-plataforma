<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Conta</p>
          <h1>Favoritos</h1>
          <p class="intro">Peças que você guardou para ver de novo.</p>
        </div>
        <RouterLink class="linha" to="/conta">Minha conta</RouterLink>
      </header>
      <p v-if="carregando">Carregando os favoritos...</p>
      <p v-else-if="erro" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else>
        <p v-if="ok" class="ok" role="status">{{ ok }}</p>
        <p v-if="!itens.length" class="vazio">
          Nenhum favorito.
          <RouterLink class="botao" to="/produtos">Ver produtos</RouterLink>
        </p>
        <div v-else class="grade">
          <article v-for="item in itens" :key="item.id" class="cartao">
            <RouterLink :to="`/produto/${item.id}`">
              <img :src="caminhoMidia(item.foto)" :alt="item.titulo" />
              <strong>{{ item.titulo }}</strong>
              <span>{{ moeda(item.preco) }}</span>
            </RouterLink>
            <button type="button" class="linha" :disabled="removendo === item.id" @click="remover(item.id)">Remover</button>
          </article>
        </div>
      </template>
    </template>
  </main>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { caminhoMidia } from "./home";
import { lerToken, useFavoritos } from "./favoritos";
import { requisitar } from "../../shared/http";

interface Favorito {
  id: string;
  titulo: string;
  preco: number;
  foto: string | null;
}

const rota = useRoute();
const router = useRouter();
const favoritos = useFavoritos();
const token = ref(lerToken());
const carregando = ref(false);
const erro = ref("");
const ok = ref("");
const removendo = ref("");
const itens = ref<Favorito[]>([]);

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

async function carregar() {
  erro.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/conta/favoritos", { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (!resposta.ok) throw new Error("favoritos");
    const corpo = (await resposta.json()) as { itens?: Favorito[] };
    itens.value = corpo.itens ?? [];
  } catch {
    erro.value = "Não foi possível carregar os favoritos.";
  } finally {
    carregando.value = false;
  }
}

async function remover(id: string) {
  ok.value = "";
  erro.value = "";
  removendo.value = id;
  try {
    const resposta = await requisitar(`/api/conta/favoritos/${encodeURIComponent(id)}`, {
      method: "DELETE",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) throw new Error("remover");
    if (favoritos.tem(id)) favoritos.alternar(id);
    ok.value = "Removido dos favoritos.";
    await carregar();
  } catch {
    erro.value = "Não foi possível remover o favorito.";
  } finally {
    removendo.value = "";
  }
}

onMounted(() => {
  if (!token.value) {
    void router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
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

h1 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }

.grade {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
  gap: 0.85rem;
}

.cartao,
.vazio {
  display: grid;
  gap: 0.55rem;
  padding: 1rem;
  border-radius: 18px;
  background: #fff;
}

.cartao a {
  display: grid;
  gap: 0.35rem;
  color: inherit;
  text-decoration: none;
}

img {
  width: 100%;
  aspect-ratio: 1;
  object-fit: cover;
  border-radius: 12px;
  background: #f7f4ee;
}

.botao,
.linha,
.aviso button {
  min-height: 44px;
  border: 0;
  border-radius: 999px;
  font: inherit;
  font-weight: 800;
  cursor: pointer;
}

.botao,
.aviso button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  padding: 0 1rem;
  background: #e8772a;
  color: #fff;
  text-decoration: none;
}

.linha {
  display: inline-flex;
  align-items: center;
  padding: 0 1rem;
  background: transparent;
  color: #0f6e6e;
}

.aviso { color: #9b2c2c; }
.ok { color: #0f6e6e; font-weight: 800; }
.linha:disabled { opacity: 0.7; cursor: wait; }
</style>
