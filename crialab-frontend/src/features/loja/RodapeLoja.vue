<template>
  <footer class="rodape">
    <div class="miolo">
      <p v-if="carregando" class="aviso">Carregando o rodapé...</p>
      <p v-else-if="erro" class="aviso" role="alert">
        {{ erro }}
        <button type="button" @click="carregar">Tentar de novo</button>
      </p>
      <template v-else-if="dados">
        <section v-if="dados.parceiros.length" class="parceiros">
          <p class="titulo">Parceiros</p>
          <div class="faixa">
            <figure v-for="p in dados.parceiros" :key="p.id" class="marca" :title="p.nome">
              <ParceiroMarca :nome="p.nome" :logo="p.logo" :url="p.url" />
            </figure>
          </div>
        </section>
        <div class="grade">
          <div class="bloco marca-loja">
            <img :src="logo" alt="Cria Lab" />
            <div>
              <strong>{{ dados.identidade.nome || "Cria Lab DM" }}</strong>
              <p>Impressão 3D com cara de oficina</p>
              <p v-if="preenchido(dados.identidade.endereco)">{{ dados.identidade.endereco }}</p>
              <p v-if="preenchido(dados.identidade.horario)">{{ dados.identidade.horario }}</p>
            </div>
          </div>
          <div class="bloco">
            <p class="titulo">Contato</p>
            <a v-if="preenchido(dados.identidade.email)" class="link" :href="`mailto:${dados.identidade.email}`">{{ dados.identidade.email }}</a>
            <a v-if="preenchido(dados.identidade.telefone)" class="link" :href="telefoneLoja">{{ dados.identidade.telefone }}</a>
            <div class="redes">
              <a v-for="rede in redes" :key="rede.nome" class="rede" :href="rede.href" target="_blank" rel="noopener">{{ rede.nome }}</a>
            </div>
          </div>
          <nav class="bloco" aria-label="Loja">
            <p class="titulo">Loja</p>
            <RouterLink class="link" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'pronta-entrega' } }" custom v-slot="{ href, navigate }">
              <a class="link" :href="href" @click="navigate">Pronta Entrega</a>
            </RouterLink>
            <RouterLink class="link" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'sob-demanda' } }" custom v-slot="{ href, navigate }">
              <a class="link" :href="href" @click="navigate">Sob Demanda</a>
            </RouterLink>
            <RouterLink class="link" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'personalizado' } }" custom v-slot="{ href, navigate }">
              <a class="link" :href="href" @click="navigate">Personalizados</a>
            </RouterLink>
            <RouterLink class="link" to="/sobre">Sobre a Cria Lab</RouterLink>
            <RouterLink class="link" to="/contato">Contato</RouterLink>
            <RouterLink class="link" to="/trocas">Trocas e devoluções</RouterLink>
            <RouterLink class="link" to="/privacidade">Privacidade</RouterLink>
          </nav>
        </div>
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
import ParceiroMarca from "./ParceiroMarca.vue";
import { requisitar } from "../../shared/http";

const logo = "/marca/logo-colorida.png";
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
  margin-top: 3.5rem;
  color: #fff;
  background: linear-gradient(180deg, #1c2433 0%, #141a24 100%);
}

.miolo {
  width: min(1120px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.75rem 0 1.25rem;
}

.aviso,
.titulo {
  font-weight: 800;
}

.aviso button,
.link,
.rede {
  min-height: 44px;
}

.aviso button,
.rede {
  border: 0;
  border-radius: 12px;
  background: rgba(255, 255, 255, 0.08);
  color: #fff;
  font: inherit;
  font-weight: 700;
  cursor: pointer;
}

.aviso button {
  margin-left: 0.75rem;
  padding: 0.4rem 0.8rem;
}

.parceiros {
  margin-bottom: 1.5rem;
  padding-bottom: 1.25rem;
  border-bottom: 1px solid rgba(255, 255, 255, 0.1);
  text-align: center;
}

.titulo {
  margin: 0 0 0.75rem;
  color: rgba(255, 255, 255, 0.55);
  font-size: 0.78rem;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

.faixa {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  justify-content: center;
}

.marca {
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 56px;
  margin: 0;
  padding: 0.5rem 1rem;
  border-radius: 14px;
  background: #fff;
  color: #1b2430;
}

.marca :deep(a),
.marca :deep(img),
.marca :deep(span) {
  display: flex;
  align-items: center;
  justify-content: center;
  color: inherit;
  text-decoration: none;
}

.marca :deep(img) {
  max-width: min(150px, 38vw);
  max-height: 40px;
}

.grade,
.bloco {
  display: grid;
  gap: 0.75rem;
}

.marca-loja {
  grid-template-columns: auto 1fr;
  align-items: start;
}

.marca-loja img {
  height: 52px;
  padding: 6px;
  border-radius: 14px;
  background: #fff;
}

.marca-loja p,
.base {
  margin: 0;
  color: rgba(255, 255, 255, 0.62);
}

.link,
.rede {
  display: inline-flex;
  align-items: center;
  width: fit-content;
  color: #fff;
  font-weight: 700;
  text-decoration: none;
}

.redes {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem;
}

.rede {
  padding: 0.4rem 0.7rem;
}

.base {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem 1.5rem;
  margin-top: 1.5rem;
}

@media (min-width: 900px) {
  .grade {
    grid-template-columns: 1.35fr 1fr 1fr;
    align-items: start;
  }
}
</style>
