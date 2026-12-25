<template>
  <div class="miolo">
    <header class="cabeca-pagina">
      <h1>Fale com a oficina</h1>
      <p class="discreto">Tire uma dúvida, peça orçamento ou conte como foi. No WhatsApp a resposta sai mais rápido.</p>
    </header>

    <p v-if="carregando" role="status">Carregando o contato...</p>
    <AvisoErro v-else-if="erroRede && !contato" :texto="erroRede" @tentar="carregar" />

    <div v-else-if="contato" class="colunas">
      <aside>
        <a v-if="contato.whatsappHref" class="canal destaque" :href="contato.whatsappHref" target="_blank" rel="noopener">
          <MessageCircle :size="24" aria-hidden="true" /><span><strong>WhatsApp</strong>Conversar agora</span>
        </a>
        <a v-if="contato.emailHref" class="canal" :href="contato.emailHref">
          <Mail :size="24" aria-hidden="true" /><span><strong>E-mail</strong>{{ contato.email }}</span>
        </a>
        <a v-if="contato.telefoneHref" class="canal" :href="contato.telefoneHref">
          <Phone :size="24" aria-hidden="true" /><span><strong>Telefone</strong>{{ contato.telefone }}</span>
        </a>
        <p v-if="contato.endereco || contato.horario" class="canal">
          <MapPin :size="24" aria-hidden="true" /><span><strong v-if="contato.endereco">{{ contato.endereco }}</strong>{{ contato.horario }}</span>
        </p>
      </aside>

      <form class="formulario" novalidate @submit.prevent="enviar">
        <h2>Escreva para a gente</h2>
        <AvisoErro v-if="erroRede" :texto="erroRede" @tentar="enviar" />
        <p v-if="enviado" class="aviso-ok" role="status"><Check :size="20" aria-hidden="true" />Mensagem enviada. A resposta chega no e-mail que você informou.</p>
        <p v-else-if="erros.length" class="aviso-erro" role="alert">Confira os campos marcados antes de enviar.</p>
        <div class="dupla">
          <label class="campo">
            Nome
            <input v-model="nome" type="text" maxlength="120" autocomplete="name" :aria-invalid="!!erroNome" />
            <span v-if="erroNome" class="erro-campo">{{ erroNome }}</span>
          </label>
          <label class="campo">
            E-mail
            <input v-model="email" type="email" maxlength="180" autocomplete="email" :aria-invalid="!!erroEmail" />
            <span v-if="erroEmail" class="erro-campo">{{ erroEmail }}</span>
          </label>
        </div>
        <label class="campo">
          Assunto
          <select v-model="tipo" :aria-invalid="!!erroTipo">
            <option value="duvida">Dúvida</option>
            <option value="orcamento">Orçamento</option>
            <option value="sugestao">Sugestão</option>
            <option value="elogio">Elogio</option>
            <option value="reclamacao">Reclamação</option>
            <option value="outro">Outro</option>
          </select>
          <span v-if="erroTipo" class="erro-campo">{{ erroTipo }}</span>
        </label>
        <label class="campo">
          Mensagem
          <small v-if="tipo === 'orcamento'">Conte o que quer imprimir, a quantidade e se já tem foto ou arquivo.</small>
          <textarea v-model="texto" rows="6" maxlength="4000" :aria-invalid="!!erroTexto"></textarea>
          <span v-if="erroTexto" class="erro-campo">{{ erroTexto }}</span>
        </label>
        <button class="botao" type="submit" :disabled="enviando">{{ enviando ? "Enviando..." : "Enviar mensagem" }}</button>
      </form>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from "vue";
import { Check, Mail, MapPin, MessageCircle, Phone } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import { lerToken } from "./favoritos";
import { requisitar } from "../../shared/http";

interface Contato {
  email: string | null;
  emailHref: string | null;
  telefone: string | null;
  telefoneHref: string | null;
  whatsappHref: string | null;
  endereco: string | null;
  horario: string | null;
  nomeConta: string | null;
  emailConta: string | null;
}

const contato = ref<Contato | null>(null);
const carregando = ref(false);
const enviando = ref(false);
const erroRede = ref("");
const enviado = ref(false);
const erros = ref<string[]>([]);
const nome = ref("");
const email = ref("");
const tipo = ref("duvida");
const texto = ref("");

const erroNome = computed(() => erros.value.find((item) => item.startsWith("Diga como") || item.startsWith("Use um nome")));
const erroEmail = computed(() => erros.value.find((item) => item.startsWith("Informe um e-mail")));
const erroTipo = computed(() => erros.value.find((item) => item.startsWith("Escolha o tipo")));
const erroTexto = computed(() => erros.value.find((item) => item.startsWith("Escreva a mensagem") || item.startsWith("A mensagem passou")));

function cabecalhos(): Record<string, string> {
  const token = lerToken();
  return token ? { Authorization: `Bearer ${token}` } : {};
}

async function carregar() {
  erroRede.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/loja/contato", { headers: cabecalhos() });
    if (!resposta.ok) throw new Error("contato");
    const corpo = (await resposta.json()) as Contato;
    contato.value = corpo;
    if (!nome.value && corpo.nomeConta) nome.value = corpo.nomeConta;
    if (!email.value && corpo.emailConta) email.value = corpo.emailConta;
  } catch {
    erroRede.value = "Não foi possível carregar o contato.";
  } finally {
    carregando.value = false;
  }
}

async function enviar() {
  erroRede.value = "";
  enviado.value = false;
  erros.value = [];
  enviando.value = true;
  try {
    const resposta = await requisitar("/api/loja/contato", {
      method: "POST",
      headers: { "Content-Type": "application/json", ...cabecalhos() },
      body: JSON.stringify({
        nome: nome.value,
        email: email.value,
        tipo: tipo.value,
        texto: texto.value,
      }),
    });
    if (resposta.status === 400) {
      const corpo = (await resposta.json()) as { erros?: string[] };
      erros.value = corpo.erros ?? [];
      return;
    }
    if (!resposta.ok) throw new Error("envio");
    enviado.value = true;
    texto.value = "";
    tipo.value = "duvida";
    nome.value = contato.value?.nomeConta ?? "";
    email.value = contato.value?.emailConta ?? "";
  } catch {
    erroRede.value = "Não foi possível enviar a mensagem.";
  } finally {
    enviando.value = false;
  }
}

void carregar();
</script>

<style scoped>
.colunas {
  display: grid;
  gap: 2.5rem;
}

aside {
  display: grid;
  gap: 0.6rem;
  align-content: start;
}

.canal {
  display: flex;
  gap: 1rem;
  align-items: center;
  min-height: 72px;
  padding: 0.75rem 1.1rem;
  border: 1px solid var(--linha);
  border-radius: var(--raio);
  color: var(--tinta);
  text-decoration: none;
  overflow-wrap: anywhere;
}

a.canal:hover {
  border-color: var(--tinta);
}

.canal svg {
  flex: none;
}

.canal strong {
  display: block;
}

.canal.destaque {
  border-color: transparent;
  background: var(--verde);
  color: #fff;
}

.canal.destaque:hover {
  background: var(--verde-escuro);
}

.dupla {
  display: grid;
  gap: 1.1rem;
}

[aria-invalid="true"] {
  border-color: var(--erro) !important;
}

.formulario .botao {
  justify-self: start;
}

@media (min-width: 900px) {
  .colunas {
    grid-template-columns: 340px minmax(0, 1fr);
    gap: 4rem;
  }

  .dupla {
    grid-template-columns: 1fr 1fr;
    align-items: start;
  }
}
</style>
