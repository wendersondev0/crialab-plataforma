<template>
  <AdminQuadro titulo="Usuários" intro="Contas da loja e papéis de acesso." :estado="estado" :abas="abas" @recarregar="carregar">
    <template v-if="aba === 'contas'">
      <form class="adm-form" @submit.prevent="carregar"><label>Buscar<input v-model="busca" type="search" placeholder="Nome, e-mail, telefone ou documento" /></label><button class="adm-linha">Filtrar</button></form>
      <form class="adm-cartao" autocomplete="off" @submit.prevent="salvar">
        <h2>{{ edicao.id ? `Editar ${edicao.nome}` : "Nova conta" }}</h2>
        <div class="adm-form">
          <label>Nome<input v-model="edicao.nome" required maxlength="80" /></label>
          <label>E-mail<input v-model="edicao.email" type="email" required maxlength="120" /></label>
          <label>Telefone<input v-model="edicao.telefone" type="tel" maxlength="20" /></label>
          <label>Documento<input v-model="edicao.documento" maxlength="20" /></label>
          <label>{{ edicao.id ? "Nova senha (opcional)" : "Senha" }}<input v-model="edicao.senha" type="password" autocomplete="new-password" :required="!edicao.id" /></label>
          <label>Confirmar senha<input v-model="edicao.confirmar" type="password" autocomplete="new-password" :required="!!edicao.senha" /></label>
          <label v-if="!edicao.id" class="marca"><input v-model="edicao.administrador" type="checkbox" />Administrador</label>
        </div>
        <div class="adm-acoes"><button class="adm-botao" :disabled="estado.agindo">{{ edicao.id ? "Salvar conta" : "Criar conta" }}</button><button v-if="edicao.id" class="adm-linha" type="button" @click="edicao = vazia()">Cancelar edição</button></div>
      </form>
      <p v-if="!pessoas.length" class="adm-vazio">Nenhuma conta encontrada.</p>
      <div class="adm-grade lista">
        <article v-for="pessoa in pessoas" :key="pessoa.id" class="adm-cartao">
          <div class="adm-topo"><strong>{{ pessoa.nome }}{{ pessoa.eu ? " (você)" : "" }}</strong><span v-if="pessoa.bloqueado" class="adm-selo" data-tom="alerta">bloqueada</span></div>
          <p>{{ pessoa.email }}</p>
          <p class="adm-discreto">{{ pessoa.papeis.map(rotulo).join(", ") || "Sem papel" }} · desde {{ dataCurta(pessoa.criadoEm) }}</p>
          <div class="adm-acoes">
            <button class="adm-linha" @click="editar(pessoa)">Editar</button>
            <template v-if="!pessoa.eu">
              <button class="adm-linha" :disabled="estado.agindo" @click="alternarBloqueio(pessoa)">{{ pessoa.bloqueado ? "Desbloquear" : "Bloquear" }}</button>
              <button v-if="!pessoa.temHistorico" class="adm-linha perigo" :disabled="estado.agindo" @click="apagar(pessoa)">Apagar</button>
            </template>
          </div>
        </article>
      </div>
    </template>

    <template v-else>
      <section class="adm-cartao">
        <h2>Papéis</h2>
        <div v-for="papel in papeis" :key="papel.nome" class="adm-saldo">
          <span>{{ rotulo(papel.nome) }} · {{ papel.pessoas }} pessoa(s)</span>
          <span v-if="papel.sistema" class="adm-selo" data-tom="mudo">do sistema</span>
          <button v-else class="adm-linha perigo acao" :disabled="estado.agindo" @click="excluirPapel(papel.nome)">Excluir</button>
        </div>
        <form class="adm-form" @submit.prevent="criarPapel"><label>Novo papel<input v-model="papelNovo" required minlength="2" maxlength="40" /></label><button class="adm-linha" :disabled="estado.agindo">Criar papel</button></form>
      </section>
      <form v-for="pessoa in pessoas" :key="pessoa.id" class="adm-cartao" @submit.prevent="salvarPapeis(pessoa)">
        <strong>{{ pessoa.nome }}</strong> <span class="adm-discreto">{{ pessoa.email }}</span>
        <div class="adm-acoes">
          <label v-for="papel in papeis" :key="papel.nome" class="marca"><input v-model="pessoa.papeis" type="checkbox" :value="papel.nome" />{{ rotulo(papel.nome) }}</label>
          <button class="adm-linha" :disabled="estado.agindo">Salvar papéis</button>
        </div>
      </form>
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { useRoute } from "vue-router";
import { dataCurta } from "../../shared/formato";
import AdminQuadro from "./AdminQuadro.vue";
import { useAdmin } from "./useAdmin";

interface Pessoa { id: string; nome: string; email: string; telefone: string; documento: string; papeis: string[]; bloqueado: boolean; temHistorico: boolean; eu: boolean; criadoEm: string }
interface Papel { nome: string; pessoas: number; sistema: boolean }

const BASE = "/api/admin/usuarios";
const BASE_PAPEIS = "/api/admin/papeis";
const rota = useRoute();
const { estado, ler, enviar } = useAdmin();
const busca = ref("");
const papelNovo = ref("");
const pessoas = ref<Pessoa[]>([]);
const papeis = ref<Papel[]>([]);
const edicao = ref(vazia());
const aba = computed(() => (rota.query.aba === "papeis" ? "papeis" : "contas"));
const abas = computed(() => [
  { nome: "Contas", para: "/admin/usuarios", ativa: aba.value === "contas" },
  { nome: "Papéis", para: { path: "/admin/usuarios", query: { aba: "papeis" } }, ativa: aba.value === "papeis" },
]);

function vazia() {
  return { id: "", nome: "", email: "", telefone: "", documento: "", senha: "", confirmar: "", administrador: false };
}

function rotulo(papel: string) {
  return papel === "Usuario" ? "Usuário" : papel;
}

function editar({ id, nome, email, telefone, documento }: Pessoa) {
  edicao.value = { ...vazia(), id, nome, email, telefone, documento };
  window.scrollTo({ top: 0 });
}

async function carregar() {
  const dados = await ler<{ pessoas: Pessoa[]; papeis: Papel[] }>(`${BASE}?${new URLSearchParams({ q: busca.value })}`);
  if (!dados) return;
  pessoas.value = dados.pessoas;
  papeis.value = dados.papeis;
}

async function gravar(metodo: "POST" | "PUT" | "DELETE", url: string, corpo: unknown, mensagem: string) {
  const gravou = await enviar(metodo, url, corpo, mensagem);
  if (gravou) await carregar();
  return gravou;
}

async function salvar() {
  const { id, ...corpo } = edicao.value;
  const gravou = id ? await gravar("PUT", `${BASE}/${id}`, corpo, "Conta atualizada.") : await gravar("POST", BASE, corpo, "Conta criada.");
  if (gravou) edicao.value = vazia();
}

async function alternarBloqueio(pessoa: Pessoa) {
  const mensagem = pessoa.bloqueado ? "Conta desbloqueada." : "Conta bloqueada. Essa pessoa não consegue entrar.";
  await gravar("POST", `${BASE}/${pessoa.id}/bloqueio`, undefined, mensagem);
}

async function apagar(pessoa: Pessoa) {
  if (window.confirm(`Apagar a conta de ${pessoa.nome}? Isso não pode ser desfeito.`)) await gravar("DELETE", `${BASE}/${pessoa.id}`, undefined, "Conta apagada.");
}

async function salvarPapeis(pessoa: Pessoa) {
  if (!(await gravar("PUT", `${BASE}/${pessoa.id}/papeis`, { papeis: pessoa.papeis }, `Papéis de ${pessoa.nome} atualizados.`))) await carregar();
}

async function criarPapel() {
  if (await gravar("POST", BASE_PAPEIS, { nome: papelNovo.value }, "Papel criado.")) papelNovo.value = "";
}

async function excluirPapel(nome: string) {
  if (window.confirm(`Excluir o papel ${nome}?`)) await gravar("DELETE", `${BASE_PAPEIS}/${encodeURIComponent(nome)}`, undefined, "Papel apagado.");
}

onMounted(carregar);
</script>

<style scoped>
.lista { margin-top: 1rem; }
.acao { padding: 0 1rem; }
</style>
