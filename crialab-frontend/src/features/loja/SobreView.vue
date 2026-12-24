<template>
  <div class="loja">
    <header class="topo">
      <RouterLink class="marca" to="/">Cria Lab DM</RouterLink>
      <p class="atalho">Sobre</p>
    </header>

    <main class="miolo">
      <p v-if="carregando" class="aviso">Carregando o sobre...</p>
      <Message v-else-if="erro" severity="error" :closable="false">
        {{ erro }}
        <Button class="tentar" label="Tentar de novo" @click="carregar" />
      </Message>

      <template v-else-if="dados">
        <section class="abertura">
          <img class="mascote" :src="mascote" alt="Mascote da Cria Lab DM" />
          <div>
            <img class="letreiro" :src="letreiro" alt="Cria Lab" />
            <h1>{{ dados.identidade.nome || "Cria Lab DM" }}</h1>
            <p class="slogan">Oficina de impressão 3D que transforma ideia em peça — pronta, sob demanda ou do seu jeito.</p>
            <p class="lead">A Cria Lab DM nasce da bancada: filamento, impressora e muita vontade de criar. Fazemos decoração, chaveiros, utilidades, moldes e o que mais couber na sua imaginação. Se dá para modelar e imprimir, a gente conversa.</p>
            <div class="ctas">
              <RouterLink class="botao" to="/produtos">Ver produtos</RouterLink>
              <RouterLink class="botao secundario" to="/produtos?ModalidadeFiltro=personalizado">Peças personalizadas</RouterLink>
              <a class="botao linha" :href="whatsappSobre(dados.identidade.whatsapp)" target="_blank" rel="noopener">Falar no WhatsApp</a>
            </div>
          </div>
        </section>

        <section class="bloco">
          <h2>O que fazemos</h2>
          <p class="intro">Impressão 3D com cara de oficina: do estoque da mesa ao projeto sob encomenda.</p>
          <div class="pilares">
            <article>
              <h3>Impressão 3D de verdade</h3>
              <p>Projetamos e imprimimos na oficina: do protótipo à peça acabada, com material e acabamento combinados com você.</p>
            </article>
            <article>
              <h3>Pronta entrega</h3>
              <p>Chaveiros, decoração e utilidades já saídos da impressora, prontos para enviar ou retirar sem espera de produção.</p>
            </article>
            <article>
              <h3>Sob demanda</h3>
              <p>O modelo já existe na vitrine; depois do pedido a gente imprime a sua unidade no prazo combinado.</p>
            </article>
            <article>
              <h3>100% personalizado</h3>
              <p>Tem ideia, foto, logo ou medida? A gente transforma em peça. Orçamento sem compromisso antes de produzir.</p>
            </article>
          </div>
        </section>

        <section class="bloco">
          <h2>Produtos que saem da nossa impressora</h2>
          <p class="intro">Uma vitrine ampla — e espaço para o que ainda não está nela.</p>
          <ul>
            <li><strong>Decoração</strong><span>Quadros, letras, enfeites e peças que dão cara ao ambiente.</span></li>
            <li><strong>Chaveiros e brindes</strong><span>Para presente, empresa, evento ou o dia a dia com a sua cara.</span></li>
            <li><strong>Utilidades</strong><span>Suportes, organizadores e soluções práticas impressas sob medida.</span></li>
            <li><strong>Moldes e peças técnicas</strong><span>Para quem precisa de forma, encaixe ou reposição que não acha pronta.</span></li>
            <li><strong>Pintura e acabamento</strong><span>Quando a peça pede cor, verniz ou aquele detalhe a mais.</span></li>
          </ul>
        </section>

        <section class="bloco">
          <h2>Por que pedir na Cria Lab</h2>
          <p class="intro">Mensagens diretas para quem quer criar, presentear ou resolver um problema com uma peça impressa.</p>
          <div class="pilares">
            <article>
              <h3>Não achou na loja?</h3>
              <p>Manda referência no WhatsApp. Se der para imprimir, a gente faz — e se precisar adaptar, a gente adapta.</p>
            </article>
            <article>
              <h3>Do rascunho à mão</h3>
              <p>Trabalhamos com ideia solta, arquivo 3D ou só uma foto. O importante é você sair com a peça que imaginou.</p>
            </article>
            <article>
              <h3>Para pessoa e para negócio</h3>
              <p>Presente, uso pessoal, brindes de marca ou peça sob encomenda para a sua empresa: a oficina atende os dois mundos.</p>
            </article>
          </div>
        </section>

        <section class="bloco">
          <h2>Fale com a oficina</h2>
          <p class="intro">Tire dúvida, peça orçamento ou conte o que você quer criar.</p>
          <div class="contato">
            <p v-if="preenchido(dados.identidade.cnpj)"><strong>CNPJ</strong><span>{{ dados.identidade.cnpj }}</span></p>
            <p v-if="preenchido(dados.identidade.email)">
              <strong>E-mail</strong>
              <a :href="`mailto:${dados.identidade.email}`">{{ dados.identidade.email }}</a>
            </p>
            <p v-if="preenchido(dados.identidade.telefone)">
              <strong>Telefone</strong>
              <a :href="telefoneLoja">{{ dados.identidade.telefone }}</a>
            </p>
            <div v-if="preenchido(dados.identidade.endereco) || preenchido(dados.identidade.horario)">
              <p v-if="preenchido(dados.identidade.endereco)">{{ dados.identidade.endereco }}</p>
              <p v-if="preenchido(dados.identidade.horario)">{{ dados.identidade.horario }}</p>
            </div>
          </div>
        </section>

        <section v-if="dados.parceiros.length" class="bloco">
          <h2>Parceiros</h2>
          <p class="intro">Quem caminha com a gente.</p>
          <div class="parceiros">
            <figure v-for="p in dados.parceiros" :key="p.id" :title="p.nome">
              <ParceiroMarca :nome="p.nome" :logo="p.logo" :url="p.url" />
            </figure>
          </div>
        </section>
      </template>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref } from "vue";
import { RouterLink } from "vue-router";
import Button from "primevue/button";
import Message from "primevue/message";
import { preenchido, telefoneLoja, whatsappSobre, type Institucional } from "./institucional";
import ParceiroMarca from "./ParceiroMarca.vue";
import { requisitar } from "../../shared/http";

const mascote = "/marca/mascote.png";
const letreiro = "/marca/logo-colorida.png";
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
.loja {
  min-height: 100vh;
  color: #1b2430;
  background: #f7f4ee;
  font-family: "Segoe UI", sans-serif;
}

.topo {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem 1rem;
  align-items: center;
  justify-content: space-between;
  padding: 0.85rem 1rem;
  background: #e8772a;
  color: #fff;
}

.marca,
.atalho {
  margin: 0;
  color: #fff;
  font-weight: 800;
  text-decoration: none;
}

.miolo {
  width: min(1120px, calc(100% - 2rem));
  margin: 0 auto;
  padding: 1.25rem 0 2.5rem;
}

.abertura,
.bloco,
.pilares,
.contato,
.parceiros {
  display: grid;
  gap: 1rem;
}

.bloco,
.abertura {
  margin-bottom: 1.5rem;
  padding: 1rem;
  background: #fff;
  border: 2px solid #eadfce;
  border-radius: 16px;
}

h1,
h2,
h3,
p {
  margin-top: 0;
}

.mascote,
.letreiro {
  width: min(180px, 48vw);
  height: auto;
}

.slogan,
.intro,
.lead {
  color: #5c6b7a;
}

.ctas,
.contato p,
ul {
  display: grid;
  gap: 0.75rem;
}

.botao {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 44px;
  padding: 0.4rem 0.9rem;
  border-radius: 999px;
  background: #e8772a;
  color: #fff;
  font-weight: 800;
  text-align: center;
  text-decoration: none;
}

.secundario {
  background: #1f7a72;
}

.linha {
  background: transparent;
  color: #1b2430;
  border: 2px solid #eadfce;
}

ul {
  margin: 0;
  padding: 0;
  list-style: none;
}

li,
.contato p {
  margin: 0;
}

li span,
.contato span,
.contato a {
  display: block;
  color: #5c6b7a;
  font-weight: 400;
}

.contato a {
  min-height: 44px;
  color: #1b2430;
  font-weight: 700;
}

.parceiros figure {
  display: flex;
  align-items: center;
  justify-content: center;
  min-height: 100px;
  margin: 0;
  padding: 0.75rem 1rem;
  border: 2px solid #eadfce;
  border-radius: 18px;
  background: #fff;
}

.parceiros :deep(a),
.parceiros :deep(img),
.parceiros :deep(span) {
  display: flex;
  align-items: center;
  justify-content: center;
  color: inherit;
  text-decoration: none;
}

.parceiros :deep(img) {
  max-width: min(180px, 70vw);
  max-height: 72px;
}

.aviso {
  font-weight: 700;
}

.tentar {
  margin-left: 0.75rem;
}

@media (min-width: 800px) {
  .abertura {
    grid-template-columns: auto 1fr;
    align-items: center;
  }

  .pilares {
    grid-template-columns: 1fr 1fr;
  }

  .ctas {
    grid-template-columns: repeat(3, max-content);
  }

  .parceiros {
    grid-template-columns: 1fr 1fr;
  }
}
</style>
