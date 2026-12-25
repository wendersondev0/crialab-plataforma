<template>
  <MolduraConta v-if="token" titulo="Favoritos" texto="As peças que você guardou para ver de novo.">
    <p v-if="ok" class="aviso-ok" role="status"><Check :size="20" aria-hidden="true" />{{ ok }}</p>
    <GradeCarregando v-if="carregando && !itens.length" texto="Carregando os favoritos..." :quantidade="3" />
    <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />
    <EstadoVazio v-else-if="!itens.length" titulo="Nenhum favorito ainda" texto="Toque no coração de uma peça para guardar aqui.">
      <RouterLink class="botao" to="/produtos">Ver as peças</RouterLink>
    </EstadoVazio>
    <div v-else class="grade-pecas">
      <article v-for="item in itens" :key="item.id">
        <RouterLink :to="`/produto/${item.id}`">
          <img :src="caminhoMidia(item.foto)" :alt="item.titulo" loading="lazy" />
          <span>{{ item.titulo }}</span>
          <strong>{{ moeda(item.preco) }}</strong>
        </RouterLink>
        <button type="button" class="botao-texto" :aria-label="`Remover ${item.titulo} dos favoritos`" :disabled="removendo === item.id" @click="remover(item.id)"><HeartOff :size="18" aria-hidden="true" />Remover</button>
      </article>
    </div>
  </MolduraConta>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { Check, HeartOff } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import EstadoVazio from "./EstadoVazio.vue";
import GradeCarregando from "./GradeCarregando.vue";
import MolduraConta from "./MolduraConta.vue";
import { caminhoMidia, moeda } from "./home";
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
.aviso-ok {
  margin-bottom: 1.25rem;
}

.grade-pecas {
  grid-template-columns: repeat(auto-fill, minmax(min(200px, 46%), 1fr));
}

article a {
  display: grid;
  gap: 0.2rem;
  color: var(--tinta);
  text-decoration: none;
}

article strong {
  font-family: var(--fonte-titulo);
  font-size: 1.25rem;
}

article .botao-texto {
  margin-left: -0.6rem;
}

img {
  width: 100%;
  margin-bottom: 0.4rem;
  border-radius: var(--raio);
  background: var(--fundo-suave);
  aspect-ratio: 1;
  object-fit: cover;
}
</style>
