<template>
  <div>
    <section class="abertura">
      <div>
        <div>
          <h1>A oficina que transforma ideia em peça</h1>
          <p>A Cria Lab DM nasce da bancada: filamento, impressora e muita vontade de criar. Fazemos decoração, chaveiros, utilidades, moldes e o que mais couber na sua imaginação.</p>
          <div class="acoes">
            <RouterLink class="botao escuro" to="/produtos">Ver as peças</RouterLink>
            <a v-if="dados" class="botao-linha" :href="whatsappSobre(dados.identidade.whatsapp)" target="_blank" rel="noopener">Falar no WhatsApp</a>
          </div>
        </div>
        <img src="/loja/mascote.webp" alt="Mascote da Cria Lab: um joão-de-barro com óculos de realidade virtual e o ninho nas costas" width="640" height="540" />
      </div>
    </section>

    <div class="miolo">
      <p v-if="carregando" role="status">Carregando o sobre...</p>
      <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />

      <template v-else-if="dados">
        <section class="par">
          <img src="/loja/cachorrinhos.webp" alt="Miniaturas de cachorros impressas em 3D na bancada" loading="lazy" width="800" height="600" />
          <div>
            <h2>O que sai da nossa impressora</h2>
            <dl>
              <div><dt>Decoração</dt><dd>Quadros, letras, enfeites e peças que dão cara ao ambiente.</dd></div>
              <div><dt>Chaveiros e brindes</dt><dd>Para presente, empresa ou evento.</dd></div>
              <div><dt>Utilidades</dt><dd>Suportes, organizadores e soluções sob medida.</dd></div>
              <div><dt>Moldes e peças técnicas</dt><dd>Forma, encaixe ou reposição que não se acha pronta.</dd></div>
              <div><dt>Pintura e acabamento</dt><dd>Quando a peça pede cor, verniz ou um detalhe a mais.</dd></div>
            </dl>
          </div>
        </section>

        <section class="par invertido">
          <img src="/loja/chaveiros.webp" alt="Chaveiros personalizados com a marca de um cliente" loading="lazy" width="800" height="600" />
          <div>
            <h2>Do rascunho à sua mão</h2>
            <p>Trabalhamos com ideia solta, arquivo 3D ou só uma foto. Se dá para modelar e imprimir, a gente conversa. Se precisar adaptar, a gente adapta.</p>
            <p>Atendemos presente, uso pessoal, brinde de marca e peça sob encomenda para empresa. O orçamento é sem compromisso e vem antes de produzir.</p>
            <RouterLink class="botao" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'personalizado' } }">Pedir uma peça minha</RouterLink>
          </div>
        </section>

        <section class="fim">
          <h2>Venha conversar</h2>
          <p>
            <a v-if="preenchido(dados.identidade.telefone)" :href="telefoneLoja">{{ dados.identidade.telefone }}</a>
            <a v-if="preenchido(dados.identidade.email)" :href="`mailto:${dados.identidade.email}`">{{ dados.identidade.email }}</a>
          </p>
          <p v-if="preenchido(dados.identidade.endereco)">{{ dados.identidade.endereco }}</p>
          <p v-if="preenchido(dados.identidade.horario)">{{ dados.identidade.horario }}</p>
          <p v-if="preenchido(dados.identidade.cnpj)" class="discreto">CNPJ {{ dados.identidade.cnpj }}</p>
        </section>
      </template>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { RouterLink } from "vue-router";
import AvisoErro from "./AvisoErro.vue";
import { preenchido, telefoneLoja, whatsappSobre, type Institucional } from "./institucional";
import { requisitar } from "../../shared/http";

const dados = ref<Institucional | null>(null);
const carregando = ref(false);
const erro = ref("");

async function carregar() {
  erro.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/loja/sobre");
    if (!resposta.ok) throw new Error("sobre");
    dados.value = (await resposta.json()) as Institucional;
  } catch {
    erro.value = "Não foi possível carregar o sobre.";
  } finally {
    carregando.value = false;
  }
}

void carregar();
</script>

<style scoped>
.abertura {
  background: var(--laranja);
}

.abertura > div {
  display: grid;
  gap: 1.5rem;
  align-items: center;
  width: min(1200px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 2.5rem 0;
}

.abertura h1 {
  max-width: 15ch;
  font-size: clamp(2.1rem, 1.5rem + 2.8vw, 3.6rem);
  font-weight: 800;
  line-height: 1.04;
}

.abertura p {
  max-width: 52ch;
  margin: 1rem 0 1.5rem;
  font-size: 1.1rem;
}

.abertura img {
  width: min(320px, 70%);
  height: auto;
  margin: 0 auto;
}

.escuro,
.escuro:hover {
  background: var(--tinta);
}

.acoes {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
}

.par {
  display: grid;
  gap: 1.5rem;
  align-items: center;
  margin-bottom: 4rem;
}

.par img {
  width: 100%;
  height: auto;
  border-radius: var(--raio);
  aspect-ratio: 4 / 3;
  object-fit: cover;
}

.par p {
  max-width: 58ch;
  margin-top: 0.9rem;
}

.par .botao {
  margin-top: 1.5rem;
}

dl {
  margin: 1rem 0 0;
}

dl div {
  padding: 0.7rem 0;
  border-bottom: 1px solid var(--linha);
}

dt {
  font-weight: 650;
}

dd {
  margin: 0;
  color: var(--tinta-suave);
}

.fim {
  display: grid;
  gap: 0.75rem;
}

.fim a {
  display: inline-flex;
  align-items: center;
  min-height: 44px;
  margin-right: 1.5rem;
  font-size: 1.15rem;
  font-weight: 650;
}

@media (min-width: 860px) {
  .abertura > div {
    grid-template-columns: 1.5fr 1fr;
    padding: 3.5rem 0;
  }

  .abertura img {
    width: 100%;
  }

  .par {
    grid-template-columns: 1fr 1fr;
    gap: 4rem;
    margin-bottom: 5.5rem;
  }

  .invertido img {
    order: 1;
  }
}
</style>
