<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <template v-else>
      <header class="cabeca">
        <div>
          <p class="olho">Conta</p>
          <h1>Perguntas</h1>
          <p class="intro">O que você perguntou nos anúncios e o que a oficina respondeu.</p>
        </div>
        <RouterLink class="linha" to="/conta">Minha conta</RouterLink>
      </header>
      <nav class="kpis" aria-label="Filtros">
        <RouterLink v-for="item in filtros" :key="item.id" :to="{ path: '/conta/perguntas', query: { filtro: item.id } }" custom v-slot="{ href, navigate }">
          <a :href="href" :aria-current="filtro === item.id ? 'page' : undefined" @click="navigate">
            <strong>{{ item.total }}</strong>
            <span>{{ item.nome }}</span>
          </a>
        </RouterLink>
      </nav>
      <p v-if="carregando">Carregando as perguntas...</p>
      <p v-else-if="erro" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else>
        <p v-if="!perguntas.length" class="vazio">
          {{ total === 0 ? "Você ainda não fez perguntas nos anúncios." : "Nenhuma pergunta nesse filtro." }}
          <RouterLink class="botao" to="/produtos">Ver produtos</RouterLink>
        </p>
        <article v-for="item in perguntas" :key="item.id" class="cartao">
          <div class="topo">
            <div>
              <strong>{{ item.produtoId }}</strong>
              <p class="intro">{{ quando(item.criadoEm) }}</p>
            </div>
            <span class="selo">{{ respondida(item.resposta) ? "Respondida" : "Aguardando" }}</span>
          </div>
          <p>{{ item.texto }}</p>
          <p class="intro">{{ respondida(item.resposta) ? item.resposta : "A oficina ainda não respondeu." }}</p>
          <RouterLink class="linha" :to="`/produto/${item.produtoId}`">Ver produto</RouterLink>
        </article>
      </template>
    </template>
  </main>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { lerToken } from "./sessao";
import { requisitar } from "../../shared/http";

interface Pergunta {
  id: string;
  produtoId: string;
  texto: string;
  resposta: string;
  criadoEm: string;
}

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const erro = ref("");
const total = ref(0);
const aguardando = ref(0);
const respondidas = ref(0);
const perguntas = ref<Pergunta[]>([]);
const filtro = computed(() => {
  const valor = rota.query.filtro;
  return valor === "aguardando" || valor === "respondidas" ? valor : "todas";
});
const filtros = computed(() => [
  { id: "todas", nome: "Todas", total: total.value },
  { id: "aguardando", nome: "Aguardando", total: aguardando.value },
  { id: "respondidas", nome: "Respondidas", total: respondidas.value },
]);

function respondida(resposta: string) {
  return resposta.trim().length > 0;
}

function quando(iso: string) {
  const data = new Date(iso);
  const parte = (numero: number) => String(numero).padStart(2, "0");
  return `${parte(data.getDate())}/${parte(data.getMonth() + 1)}/${data.getFullYear()}`;
}

async function carregar() {
  erro.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar(`/api/conta/perguntas?filtro=${filtro.value}`, {
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (!resposta.ok) throw new Error("perguntas");
    const corpo = (await resposta.json()) as {
      total?: number;
      aguardando?: number;
      respondidas?: number;
      perguntas?: Pergunta[];
    };
    total.value = corpo.total ?? 0;
    aguardando.value = corpo.aguardando ?? 0;
    respondidas.value = corpo.respondidas ?? 0;
    perguntas.value = corpo.perguntas ?? [];
  } catch {
    erro.value = "Não foi possível carregar as perguntas.";
  } finally {
    carregando.value = false;
  }
}

onMounted(() => {
  if (!token.value) {
    void router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
    return;
  }
  void carregar();
});

watch(filtro, () => {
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

.cabeca,
.topo {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  align-items: center;
  justify-content: space-between;
}

.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }

.kpis {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(120px, 1fr));
  gap: 0.5rem;
  margin: 1rem 0;
}

.kpis a,
.cartao,
.vazio {
  border-radius: 18px;
  background: #fff;
}

.kpis a {
  display: grid;
  min-height: 64px;
  padding: 0.55rem 0.75rem;
  color: inherit;
  text-decoration: none;
}

.kpis a[aria-current="page"] { outline: 2px solid #e8772a; }

.cartao,
.vazio {
  display: grid;
  gap: 0.55rem;
  margin-bottom: 0.85rem;
  padding: 1rem;
}

.selo {
  padding: 0.2rem 0.55rem;
  border-radius: 999px;
  background: #f7f4ee;
  font-weight: 800;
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
  width: fit-content;
  padding: 0 1rem;
  background: transparent;
  color: #0f6e6e;
  text-decoration: none;
}

.aviso { color: #9b2c2c; }
</style>
