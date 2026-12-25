<template>
  <footer class="rodape">
    <div class="miolo">
      <p v-if="carregando">Carregando o rodapé...</p>
      <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />
      <template v-else-if="dados">
        <div class="grade">
          <div class="marca-loja">
            <img src="/loja/logo.webp" alt="Cria Lab" width="145" height="48" />
            <p>Oficina de impressão 3D. Peças prontas, sob demanda e do seu jeito.</p>
            <p v-if="preenchido(dados.identidade.endereco)">{{ dados.identidade.endereco }}</p>
            <p v-if="preenchido(dados.identidade.horario)">{{ dados.identidade.horario }}</p>
          </div>
          <nav aria-label="Loja">
            <h2>Loja</h2>
            <RouterLink v-for="item in MODALIDADES" :key="item.id" :to="{ path: '/produtos', query: { ModalidadeFiltro: item.id } }">{{ item.nome }}</RouterLink>
          </nav>
          <nav aria-label="Ajuda">
            <h2>Ajuda</h2>
            <RouterLink to="/contato">Contato</RouterLink>
            <RouterLink to="/trocas">Trocas e devoluções</RouterLink>
            <RouterLink to="/privacidade">Privacidade</RouterLink>
            <RouterLink to="/sobre">Sobre a Cria Lab</RouterLink>
          </nav>
          <div class="contato">
            <h2>Fale com a gente</h2>
            <a v-if="preenchido(dados.identidade.telefone)" :href="telefoneLoja">{{ dados.identidade.telefone }}</a>
            <a v-if="preenchido(dados.identidade.email)" :href="`mailto:${dados.identidade.email}`">{{ dados.identidade.email }}</a>
            <div class="redes">
              <a v-for="rede in redes" :key="rede.nome" :href="rede.href" target="_blank" rel="noopener">{{ rede.nome }}</a>
            </div>
          </div>
        </div>
        <section v-if="dados.parceiros.length" class="parceiros">
          <h2>Parceiros</h2>
          <figure v-for="p in dados.parceiros" :key="p.id" :title="p.nome">
            <ParceiroMarca :nome="p.nome" :logo="p.logo" :url="p.url" />
          </figure>
        </section>
        <div class="base">
          <span>© {{ ano }} {{ dados.identidade.nome || "Cria Lab DM" }}</span>
          <span>CNPJ {{ dados.identidade.cnpj || "68.914.190/0001-96" }}</span>
        </div>
      </template>
    </div>
  </footer>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { RouterLink } from "vue-router";
import { preenchido, telefoneLoja, type Institucional } from "./institucional";
import AvisoErro from "./AvisoErro.vue";
import ParceiroMarca from "./ParceiroMarca.vue";
import { requisitar } from "../../shared/http";

const MODALIDADES = [
  { id: "pronta-entrega", nome: "Pronta Entrega" },
  { id: "sob-demanda", nome: "Sob Demanda" },
  { id: "personalizado", nome: "Personalizados" },
];
const dados = ref<Institucional | null>(null);
const carregando = ref(false);
const erro = ref("");
const ano = new Date().getUTCFullYear();

const redes = computed(() => {
  const identidade = dados.value?.identidade;
  if (!identidade) return [];
  return [
    { nome: "WhatsApp", href: identidade.whatsapp },
    { nome: "Instagram", href: identidade.instagram },
    { nome: "TikTok", href: identidade.tiktok },
    { nome: "YouTube", href: identidade.youtube },
    { nome: "Shopee", href: identidade.shopee },
    { nome: "Mercado Livre", href: identidade.mercadoLivre },
  ].filter((rede) => preenchido(rede.href));
});

async function carregar() {
  erro.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/loja/sobre");
    if (!resposta.ok) throw new Error("sobre");
    dados.value = (await resposta.json()) as Institucional;
  } catch {
    erro.value = "Não foi possível carregar o rodapé.";
  } finally {
    carregando.value = false;
  }
}

void carregar();
</script>

<style scoped>
.rodape {
  background: var(--tinta);
  color: #d5dce3;
}

.rodape .miolo {
  padding: 3rem 0 1.5rem;
}

.grade {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 2rem 1.5rem;
}

.marca-loja,
.contato {
  grid-column: 1 / -1;
}

.marca-loja {
  display: grid;
  gap: 0.75rem;
  align-content: start;
}

.marca-loja p {
  max-width: 34ch;
}

.marca-loja img {
  width: 145px;
  height: 48px;
  padding: 4px 8px;
  border-radius: 10px;
  background: #fff;
  object-fit: contain;
}

h2 {
  margin-bottom: 0.4rem !important;
  color: #fff;
  font-size: 1.05rem !important;
}

.grade a {
  display: flex;
  align-items: center;
  width: fit-content;
  min-height: 40px;
  color: #d5dce3;
  text-decoration: none;
}

.grade a:hover {
  color: #fff;
  text-decoration: underline;
}

.rodape :is(a, button):focus-visible {
  outline-color: #fff;
}

.redes {
  display: flex;
  flex-wrap: wrap;
  gap: 0 1rem;
  margin-top: 0.4rem;
}

.redes a {
  font-weight: 600;
}

.parceiros {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  align-items: center;
  margin-top: 2.5rem;
}

.parceiros h2 {
  margin: 0 0.75rem 0 0 !important;
}

.parceiros figure {
  display: grid;
  place-items: center;
  margin: 0;
  padding: 0.5rem 0.9rem;
  border-radius: 10px;
  background: #fff;
  color: var(--tinta);
}

.parceiros :deep(img) {
  display: block;
  width: auto;
  max-width: 130px;
  height: 38px;
  object-fit: contain;
}

.base {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem 1.5rem;
  margin-top: 2rem;
  padding-top: 1.25rem;
  border-top: 1px solid rgb(255 255 255 / 16%);
  color: #aab5c0;
  font-size: 0.925rem;
}

@media (min-width: 900px) {
  .grade {
    grid-template-columns: 1.4fr 0.8fr 0.9fr 1.3fr;
    gap: 2.5rem;
  }

  .marca-loja,
  .contato {
    grid-column: auto;
  }
}
</style>
