<template>
  <div>
    <section class="abertura">
      <div class="abertura-miolo">
        <div class="chamada">
          <h1>Se cabe na sua ideia, sai da nossa impressora.</h1>
          <p>Decoração, chaveiros, miniaturas e utilidades impressas em 3D. Leve uma peça pronta ou peça a sua do zero.</p>
          <div class="acoes">
            <RouterLink class="botao escuro" to="/produtos">Ver as peças</RouterLink>
            <RouterLink class="botao-linha" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'personalizado' } }">Criar uma peça minha</RouterLink>
          </div>
        </div>
        <div class="cena">
          <img class="impressa" src="/loja/dragao-dourado.webp" alt="Dragão dourado impresso em 3D pela Cria Lab" width="1000" height="952" fetchpriority="high" />
          <img class="mascote" src="/loja/mascote.webp" alt="" width="640" height="540" />
        </div>
      </div>
    </section>

    <ul class="garantias">
      <li><Truck :size="22" aria-hidden="true" />{{ home ? `Frete grátis a partir de ${moeda(home.freteGratisAPartir)}` : "Entrega ou retirada" }}</li>
      <li><CreditCard :size="22" aria-hidden="true" />Pix, boleto ou cartão</li>
      <li><RotateCcw :size="22" aria-hidden="true" /><RouterLink to="/trocas">Devolução em até 7 dias</RouterLink></li>
    </ul>

    <div class="miolo">
      <GradeCarregando v-if="carregando" texto="Carregando a loja..." />
      <AvisoErro v-else-if="erro" :texto="erro" @tentar="carregar" />

      <template v-else-if="home">
        <section v-if="home.modalidades.length">
          <h2>Como você quer a sua peça?</h2>
          <div class="modalidades">
            <RouterLink v-for="m in home.modalidades" :key="m.id" :to="{ path: '/produtos', query: { ModalidadeFiltro: m.id } }">
              <img :src="FOTO_DA_MODALIDADE[m.id] ?? FOTO_PADRAO" alt="" loading="lazy" width="800" height="600" />
              <span class="legenda">
                <strong>{{ m.nome }}</strong>
                <span>{{ m.resumo }}</span>
              </span>
            </RouterLink>
          </div>
        </section>

        <section>
          <div class="titulo-secao">
            <div>
              <h2>Saiu da oficina</h2>
              <p v-if="home.intro" class="discreto">{{ home.intro }}</p>
            </div>
            <RouterLink class="botao-texto" to="/produtos">Ver todas <ArrowRight :size="18" aria-hidden="true" /></RouterLink>
          </div>
          <nav v-if="home.categorias.length" class="temas" aria-label="Temas">
            <RouterLink v-for="c in home.categorias" :key="c.id" :to="{ path: '/busca', query: { categoria: c.id } }">{{ c.nome }}</RouterLink>
          </nav>
          <EstadoVazio v-if="!home.destaques.length" titulo="Nenhuma peça publicada ainda" texto="Volte em breve ou peça a sua sob medida." />
          <div v-else class="grade-pecas">
            <CartaoProduto v-for="p in home.destaques" :key="p.id" :peca="p" />
          </div>
        </section>
      </template>
    </div>

    <section class="sob-medida">
      <div class="sob-medida-miolo">
        <img src="/loja/dragao-grafite.webp" alt="Dragão grafite impresso em 3D sobre a bancada da oficina" loading="lazy" width="1000" height="750" />
        <div>
          <h2>Não achou? A gente cria com você.</h2>
          <ol>
            <li><strong>Conte a ideia</strong>Uma foto, um desenho, uma medida ou só a vontade.</li>
            <li><strong>Receba o orçamento</strong>Você vê o valor e o prazo antes de decidir.</li>
            <li><strong>A gente imprime</strong>Aprovou, a peça entra na fila e segue até a sua casa.</li>
          </ol>
          <div class="acoes">
            <RouterLink class="botao-linha" :to="{ path: '/produtos', query: { ModalidadeFiltro: 'personalizado' } }">Pedir orçamento</RouterLink>
            <a v-if="home?.identidade.whatsapp" class="contorno" :href="whatsappSobre(home.identidade.whatsapp)" target="_blank" rel="noopener"><MessageCircle :size="20" aria-hidden="true" />Falar no WhatsApp</a>
          </div>
        </div>
      </div>
    </section>

    <section v-if="home?.depoimentos.length" class="miolo depoimentos">
      <h2>Quem já recebeu</h2>
      <div>
        <blockquote v-for="d in home.depoimentos" :key="d.id">
          <p>“{{ d.texto }}”</p>
          <footer>{{ d.autor }}</footer>
        </blockquote>
      </div>
    </section>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import { ArrowRight, CreditCard, MessageCircle, RotateCcw, Truck } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import CartaoProduto from "./CartaoProduto.vue";
import EstadoVazio from "./EstadoVazio.vue";
import GradeCarregando from "./GradeCarregando.vue";
import { obterJson } from "../../shared/http";
import { moeda, type HomeDados } from "./home";
import { whatsappSobre } from "./institucional";

const FOTO_PADRAO = "/loja/dragao-grafite.webp";
const FOTO_DA_MODALIDADE: Record<string, string> = {
  "pronta-entrega": "/loja/cachorrinhos.webp",
  "sob-demanda": "/loja/suporte-gatinho.webp",
  personalizado: "/loja/chaveiros.webp",
};
const home = ref<HomeDados | null>(null);
const carregando = ref(true);
const erro = ref("");

async function carregar() {
  carregando.value = true;
  erro.value = "";
  try {
    home.value = await obterJson<HomeDados>("/api/loja/home");
  } catch {
    home.value = null;
    erro.value = "Não foi possível carregar a loja.";
  } finally {
    carregando.value = false;
  }
}

onMounted(carregar);
</script>

<style scoped>
.abertura {
  overflow: hidden;
  background: var(--laranja);
}

.abertura-miolo {
  display: grid;
  gap: 1.5rem;
  width: min(1200px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 2.25rem 0 0;
}

.chamada {
  display: grid;
  gap: 1.1rem;
  align-content: center;
}

.chamada h1 {
  max-width: 13ch;
  font-size: clamp(2.3rem, 1.5rem + 3.6vw, 4.2rem);
  font-weight: 800;
  letter-spacing: -0.025em;
  line-height: 1.02;
}

.chamada p {
  max-width: 44ch;
  font-size: 1.125rem;
}

.acoes {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
}

.escuro,
.escuro:hover {
  background: var(--tinta);
}

.escuro:hover {
  background: #0e141c;
}

.cena {
  position: relative;
  width: min(100%, 520px);
  margin: 0 auto;
  padding-top: 2rem;
}

.impressa {
  display: block;
  width: 84%;
  height: auto;
  margin-left: auto;
  border-radius: 24px 24px 0 0;
  aspect-ratio: 1;
  object-fit: cover;
  animation: imprimir 1.5s steps(26, end) both;
}

.mascote {
  position: absolute;
  bottom: -4px;
  left: 0;
  width: 42%;
  height: auto;
}

@keyframes imprimir {
  from {
    clip-path: inset(72% 0 0 0);
  }

  to {
    clip-path: inset(0 0 0 0);
  }
}

.garantias {
  display: flex;
  flex-wrap: wrap;
  gap: 0.5rem 2.5rem;
  justify-content: center;
  margin: 0;
  padding: 1rem;
  border-bottom: 1px solid var(--linha);
  list-style: none;
}

.garantias li {
  display: flex;
  gap: 0.6rem;
  align-items: center;
  font-weight: 550;
}

.garantias svg {
  flex: none;
  color: var(--verde);
}

.garantias a {
  color: inherit;
}

.miolo > section + section {
  margin-top: 4rem;
}

.modalidades {
  display: grid;
  gap: 1rem;
  margin-top: 1.25rem;
}

.modalidades a {
  position: relative;
  display: block;
  overflow: hidden;
  border-radius: var(--raio);
  color: #fff;
  text-decoration: none;
}

.modalidades img {
  object-position: center 30%;
  display: block;
  width: 100%;
  height: 100%;
  aspect-ratio: 16 / 10;
  object-fit: cover;
  transition: transform 0.6s var(--saida);
}

.modalidades a:hover img {
  transform: scale(1.04);
}

.legenda {
  position: absolute;
  inset: auto 0 0;
  display: grid;
  gap: 0.15rem;
  padding: 3.5rem 1.1rem 1rem;
  background: linear-gradient(transparent, rgb(14 20 28 / 88%) 55%);
  line-height: 1.35;
}

.legenda strong {
  font-family: var(--fonte-titulo);
  font-size: 1.4rem;
}

.titulo-secao h2 {
  margin-bottom: 0.35rem;
}

.titulo-secao {
  display: flex;
  gap: 1rem;
  align-items: end;
  justify-content: space-between;
}

.titulo-secao .botao-texto {
  flex: none;
}

.temas {
  display: flex;
  gap: 0.5rem;
  margin: 1rem -1rem 1.5rem;
  padding: 0 1rem;
  overflow-x: auto;
  scrollbar-width: none;
}

.temas a {
  display: inline-flex;
  flex: none;
  align-items: center;
  min-height: 44px;
  padding: 0 1rem;
  border: 1px solid var(--linha);
  border-radius: 999px;
  color: var(--tinta);
  font-weight: 550;
  text-decoration: none;
}

.temas a:hover {
  border-color: var(--tinta);
}

.sob-medida {
  background: var(--verde-escuro);
  color: #fff;
}

.sob-medida-miolo {
  display: grid;
  gap: 2rem;
  width: min(1200px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 3rem 0;
}

.sob-medida img {
  width: 100%;
  height: auto;
  border-radius: var(--raio);
}

.sob-medida h2 {
  font-size: clamp(1.7rem, 1.3rem + 1.7vw, 2.6rem);
}

.sob-medida ol {
  display: grid;
  gap: 1.1rem;
  margin: 1.5rem 0 2rem;
  padding: 0;
  counter-reset: passo;
  list-style: none;
}

.sob-medida li {
  position: relative;
  padding-left: 3.25rem;
  color: #d3e8e6;
  counter-increment: passo;
}

.sob-medida li::before {
  position: absolute;
  top: 0.1rem;
  left: 0;
  display: grid;
  place-items: center;
  width: 2.4rem;
  height: 2.4rem;
  border-radius: 50%;
  background: var(--laranja);
  color: var(--tinta);
  content: counter(passo);
  font-family: var(--fonte-titulo);
  font-size: 1.15rem;
  font-weight: 700;
}

.sob-medida li strong {
  display: block;
  color: #fff;
  font-size: 1.1rem;
}

.contorno {
  display: inline-flex;
  gap: 0.5rem;
  align-items: center;
  min-height: 48px;
  padding: 0 1rem;
  color: #fff;
  font-weight: 650;
}

.sob-medida a:focus-visible {
  outline-color: #fff;
}

.depoimentos > div {
  display: grid;
  gap: 2rem 3rem;
  margin-top: 1.25rem;
}

blockquote {
  margin: 0;
}

blockquote p {
  max-width: 30ch;
  font-family: var(--fonte-titulo);
  font-size: clamp(1.3rem, 1.1rem + 0.9vw, 1.75rem);
  line-height: 1.3;
}

blockquote footer {
  margin-top: 0.6rem;
  color: var(--tinta-suave);
  font-weight: 600;
}

@media (min-width: 760px) {
  .abertura-miolo {
    grid-template-columns: 1.1fr 1fr;
    gap: 2rem;
    padding: 0;
  }

  .chamada {
    padding: 3.5rem 0;
  }

  .cena {
    align-self: end;
  }

  .modalidades {
    grid-template-columns: 1.35fr 1fr 1fr;
  }

  .modalidades img {
    height: 340px;
    aspect-ratio: auto;
  }

  .temas {
    flex-wrap: wrap;
    margin-inline: 0;
    padding: 0;
  }

  .sob-medida-miolo {
    grid-template-columns: 1fr 1fr;
    gap: 4rem;
    align-items: center;
    padding: 4.5rem 0;
  }

  .depoimentos > div {
    grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));
  }
}
</style>
