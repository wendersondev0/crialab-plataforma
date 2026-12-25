<template>
  <MolduraConta v-if="token" :titulo="aba === 'dados' ? 'Meus dados' : 'Endereços'" :texto="aba === 'dados' ? `Olá, ${nomeExibido}. Aqui ficam o seu nome, contato e documento.` : 'Endereços guardados aparecem prontos na hora de finalizar a compra.'">
    <nav class="abas" aria-label="Dados da conta">
      <RouterLink v-for="item in ABAS" :key="item.id" :to="{ path: '/conta', query: { aba: item.id } }" custom v-slot="{ href, navigate }">
        <a :href="href" :aria-current="aba === item.id ? 'page' : undefined" @click="navigate">{{ item.nome }}</a>
      </RouterLink>
    </nav>

    <p v-if="ok" class="aviso-ok" role="status"><Check :size="20" aria-hidden="true" />{{ ok }}</p>

    <p v-if="carregando" role="status">Carregando os dados...</p>
    <AvisoErro v-else-if="erroRede && !dados && aba === 'dados'" :texto="erroRede" @tentar="carregar" />
    <form v-else-if="aba === 'dados'" class="formulario" @submit.prevent="salvar">
      <AvisoErro v-if="erroRede" :texto="erroRede" @tentar="salvar" />
      <ul v-if="erros.length" class="aviso-erro" role="alert">
        <li v-for="erro in erros" :key="erro">{{ erro }}</li>
      </ul>
      <label class="campo">
        Nome
        <input v-model="nomeCompleto" type="text" autocomplete="name" />
      </label>
      <label class="campo">
        E-mail
        <input :value="email" type="email" disabled />
        <small>O e-mail é o seu login e não muda por aqui.</small>
      </label>
      <label class="campo">
        Telefone
        <input v-model="telefone" type="tel" autocomplete="tel" />
      </label>
      <label class="campo">
        CPF ou CNPJ
        <input v-model="documento" type="text" />
      </label>
      <button class="botao" type="submit" :disabled="salvando">{{ salvando ? "Salvando..." : "Salvar dados" }}</button>
    </form>

    <section v-else class="enderecos">
      <AvisoErro v-if="erroEnderecos" :texto="erroEnderecos" @tentar="carregarEnderecos" />
      <p v-if="!enderecos.length" class="discreto">Nenhum endereço guardado. Inclua o primeiro abaixo.</p>
      <article v-for="item in enderecos" :key="item.id" class="cartao endereco">
        <MapPin :size="22" aria-hidden="true" />
        <div>
          <strong>{{ item.rotulo }}</strong>
          <p>{{ item.linha }}</p>
          <p class="discreto">CEP {{ item.cep }}</p>
        </div>
        <button type="button" class="botao-texto" :aria-label="`Remover ${item.rotulo}`" :disabled="removendo === item.id" @click="remover(item.id)">Remover</button>
      </article>
      <form class="formulario" @submit.prevent="guardar">
        <h2>Novo endereço</h2>
        <ul v-if="erros.length" class="aviso-erro" role="alert">
          <li v-for="erro in erros" :key="erro">{{ erro }}</li>
        </ul>
        <label class="campo">
          Apelido
          <input v-model="rotulo" type="text" placeholder="Casa, trabalho..." />
        </label>
        <label class="campo cep">
          CEP
          <input :value="cep" type="text" required inputmode="numeric" maxlength="9" autocomplete="postal-code" placeholder="00000-000" @input="digitarCep" />
        </label>
        <label class="campo">
          Endereço completo
          <input v-model="linha" type="text" required autocomplete="street-address" placeholder="Rua, número, bairro, cidade e estado" />
        </label>
        <button class="botao" type="submit" :disabled="guardando">{{ guardando ? "Guardando..." : "Guardar endereço" }}</button>
      </form>
    </section>
  </MolduraConta>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { Check, MapPin } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import MolduraConta from "./MolduraConta.vue";
import { lerToken } from "./sessao";
import { mascaraCep } from "../../shared/formato";
import { requisitar } from "../../shared/http";

interface Endereco {
  id: string;
  rotulo: string;
  cep: string;
  linha: string;
}

const ABAS = [
  { id: "dados", nome: "Dados pessoais" },
  { id: "enderecos", nome: "Endereços" },
];
const router = useRouter();
const rota = useRoute();
const token = ref(lerToken());
const aba = computed(() => (rota.query.aba === "enderecos" ? "enderecos" : "dados"));
const carregando = ref(false);
const salvando = ref(false);
const erroRede = ref("");
const erros = ref<string[]>([]);
const ok = ref("");
const dados = ref(false);
const nomeCompleto = ref("");
const email = ref("");
const telefone = ref("");
const documento = ref("");
const enderecos = ref<Endereco[]>([]);
const erroEnderecos = ref("");
const rotulo = ref("Casa");
const linha = ref("");
const cep = ref("");
const guardando = ref(false);
const removendo = ref("");
const nomeExibido = computed(() => nomeCompleto.value.trim() || "Cliente");

async function carregar() {
  erroRede.value = "";
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/conta/eu", { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (!resposta.ok) throw new Error("eu");
    const corpo = (await resposta.json()) as {
      nomeCompleto?: string | null;
      email?: string | null;
      telefoneContato?: string | null;
      documento?: string | null;
    };
    nomeCompleto.value = corpo.nomeCompleto ?? "";
    email.value = corpo.email ?? "";
    telefone.value = corpo.telefoneContato ?? "";
    documento.value = corpo.documento ?? "";
    dados.value = true;
  } catch {
    erroRede.value = "Não foi possível carregar os dados.";
  } finally {
    carregando.value = false;
  }
}

async function salvar() {
  ok.value = "";
  erroRede.value = "";
  erros.value = [];
  salvando.value = true;
  try {
    const resposta = await requisitar("/api/conta/eu", {
      method: "PUT",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${lerToken()}`,
      },
      body: JSON.stringify({
        nomeCompleto: nomeCompleto.value,
        telefoneContato: telefone.value,
        documento: documento.value,
      }),
    });
    if (!resposta.ok) {
      erros.value = await lerErros(resposta);
      if (!erros.value.length) erroRede.value = "Não foi possível salvar os dados.";
      return;
    }
    const corpo = (await resposta.json()) as {
      nomeCompleto?: string | null;
      telefoneContato?: string | null;
      documento?: string | null;
    };
    nomeCompleto.value = corpo.nomeCompleto ?? "";
    telefone.value = corpo.telefoneContato ?? "";
    documento.value = corpo.documento ?? "";
    ok.value = "Dados salvos.";
    window.dispatchEvent(new Event("crialab-conta-atualizada"));
  } catch {
    erroRede.value = "Não foi possível salvar os dados.";
  } finally {
    salvando.value = false;
  }
}

function digitarCep(evento: Event) {
  if (!(evento.target instanceof HTMLInputElement)) return;
  cep.value = mascaraCep(evento.target.value);
  evento.target.value = cep.value;
}

async function lerErros(resposta: Response) {
  try {
    const corpo = (await resposta.json()) as { erros?: string[] };
    return (corpo.erros ?? []).filter((erro) => erro.trim());
  } catch {
    return [];
  }
}

async function carregarEnderecos() {
  erroEnderecos.value = "";
  try {
    const resposta = await requisitar("/api/conta/enderecos", { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (!resposta.ok) throw new Error("enderecos");
    const corpo = (await resposta.json()) as { itens?: Endereco[] };
    enderecos.value = corpo.itens ?? [];
  } catch {
    erroEnderecos.value = "Não foi possível carregar os endereços.";
  }
}

async function guardar() {
  ok.value = "";
  erros.value = [];
  erroEnderecos.value = "";
  guardando.value = true;
  try {
    const resposta = await requisitar("/api/conta/enderecos", {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${lerToken()}`,
      },
      body: JSON.stringify({ rotulo: rotulo.value, linha: linha.value, cep: cep.value }),
    });
    if (!resposta.ok) {
      erros.value = await lerErros(resposta);
      if (!erros.value.length) erroEnderecos.value = "Não foi possível guardar o endereço.";
      return;
    }
    linha.value = "";
    cep.value = "";
    rotulo.value = "Casa";
    ok.value = "Endereço guardado.";
    await carregarEnderecos();
  } catch {
    erroEnderecos.value = "Não foi possível guardar o endereço.";
  } finally {
    guardando.value = false;
  }
}

async function remover(id: string) {
  ok.value = "";
  erroEnderecos.value = "";
  removendo.value = id;
  try {
    const resposta = await requisitar(`/api/conta/enderecos/${id}`, {
      method: "DELETE",
      headers: { Authorization: `Bearer ${lerToken()}` },
    });
    if (!resposta.ok) throw new Error("remover");
    ok.value = "Endereço removido.";
    await carregarEnderecos();
  } catch {
    erroEnderecos.value = "Não foi possível remover o endereço.";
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
  void carregarEnderecos();
});

watch(aba, () => {
  ok.value = "";
  erros.value = [];
});
</script>

<style scoped>
.abas {
  display: flex;
  gap: 1.5rem;
  margin-bottom: 1.75rem;
  border-bottom: 1px solid var(--linha);
}

.abas a {
  display: inline-flex;
  align-items: center;
  min-height: 46px;
  margin-bottom: -1px;
  border-bottom: 3px solid transparent;
  color: var(--tinta-suave);
  font-weight: 600;
  text-decoration: none;
}

.abas a[aria-current="page"] {
  border-color: var(--acao);
  color: var(--tinta);
}

.aviso-ok {
  margin-bottom: 1.25rem;
}

.formulario {
  max-width: 520px;
}

.formulario .botao {
  justify-self: start;
}

.cep {
  max-width: 12rem;
}

.enderecos {
  display: grid;
  gap: 1rem;
}

.enderecos .formulario {
  margin-top: 1.5rem;
}

.endereco {
  display: grid;
  grid-template-columns: auto 1fr auto;
  gap: 0.9rem;
}

.endereco svg {
  color: var(--verde);
}
</style>
