<template>
  <AdminQuadro titulo="Marketing" intro="Cupom da loja, parceiros do rodapé e textos do menu de ajuda." :estado="estado" :abas="abas" @recarregar="carregar">
    <form v-if="aba === 'cupom'" class="adm-cartao" @submit.prevent="salvarCupom">
      <div class="adm-form">
        <label>Código<input v-model="cupom.codigo" maxlength="40" /></label>
        <label>Desconto (%)<input v-model.number="cupom.percentual" type="number" min="0" max="90" step="0.1" required /></label>
        <label class="marca"><input v-model="cupom.ativo" type="checkbox" />Cupom ativo</label>
      </div>
      <button class="adm-botao" :disabled="estado.agindo">Salvar cupom</button>
    </form>

    <template v-else-if="aba === 'parceiros'">
      <form class="adm-cartao" @submit.prevent="salvarParceiro">
        <h2>{{ edicao.id ? "Editar parceiro" : "Novo parceiro" }}</h2>
        <div class="adm-form">
          <label>Nome<input v-model="edicao.nome" required /></label>
          <label>Link<input v-model="edicao.url" type="url" placeholder="https://" /></label>
          <label>Logo<input :key="versaoArquivo" type="file" accept="image/*" @change="escolherLogo" /></label>
          <label class="marca"><input v-model="edicao.podeAparecer" type="checkbox" />Mostrar na loja</label>
        </div>
        <div class="adm-acoes">
          <button class="adm-botao" :disabled="estado.agindo">Salvar parceiro</button>
          <button v-if="edicao.id" type="button" class="adm-linha" @click="limparEdicao">Cancelar edição</button>
        </div>
      </form>
      <p v-if="!parceiros.length" class="adm-vazio">Nenhum parceiro cadastrado.</p>
      <div v-else class="adm-grade lista">
        <article v-for="parceiro in parceiros" :key="parceiro.id" class="adm-cartao">
          <div class="adm-topo">
            <strong>{{ parceiro.nome }}</strong>
            <span class="adm-selo" :data-tom="parceiro.podeAparecer ? undefined : 'mudo'">{{ parceiro.podeAparecer ? "na loja" : "oculto" }}</span>
          </div>
          <img v-if="parceiro.logo" class="logo" :src="`/${parceiro.logo}`" :alt="`Logo ${parceiro.nome}`" />
          <p v-if="parceiro.url"><a :href="parceiro.url" target="_blank" rel="noopener">{{ parceiro.url }}</a></p>
          <div class="adm-acoes">
            <button class="adm-linha" @click="editar(parceiro)">Editar</button>
            <button class="adm-linha" :disabled="estado.agindo" @click="alternar(parceiro)">{{ parceiro.podeAparecer ? "Ocultar" : "Mostrar" }}</button>
            <button class="adm-linha perigo" :disabled="estado.agindo" @click="remover(parceiro)">Remover</button>
          </div>
        </article>
      </div>
    </template>

    <template v-else>
      <form v-for="menu in menus" :key="menu.id" class="adm-cartao" @submit.prevent="salvarAjuda(menu)">
        <label>{{ menu.id }}<textarea v-model="menu.texto" rows="3"></textarea></label>
        <div class="adm-acoes"><button class="adm-linha" :disabled="estado.agindo">Salvar texto</button></div>
      </form>
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { useRoute } from "vue-router";
import AdminQuadro from "./AdminQuadro.vue";
import { useAdmin } from "./useAdmin";

interface Parceiro { id: string; nome: string; url: string; logo: string; podeAparecer: boolean }
interface Menu { id: string; texto: string }
interface Marketing { cupom: { codigo: string; percentual: number; ativo: boolean }; parceiros: Parceiro[]; menus: Menu[] }

const BASE = "/api/admin/marketing";
const ABAS = { cupom: "Cupom", parceiros: "Parceiros", ajuda: "Menu de ajuda" };
const rota = useRoute();
const { estado, ler, enviar, enviarArquivo } = useAdmin();
const cupom = ref({ codigo: "", percentual: 0, ativo: false });
const parceiros = ref<Parceiro[]>([]);
const menus = ref<Menu[]>([]);
const edicao = ref<Parceiro>(novoParceiro());
const logo = ref<File | null>(null);
const versaoArquivo = ref(0);
const aba = computed(() => (rota.query.aba === "parceiros" || rota.query.aba === "ajuda" ? rota.query.aba : "cupom"));
const abas = computed(() => Object.entries(ABAS).map(([id, nome]) => ({ nome, para: { query: { aba: id } }, ativa: aba.value === id })));

function novoParceiro(): Parceiro {
  return { id: "", nome: "", url: "", logo: "", podeAparecer: true };
}

function limparEdicao() {
  edicao.value = novoParceiro();
  logo.value = null;
  versaoArquivo.value++;
}

function editar(parceiro: Parceiro) {
  limparEdicao();
  edicao.value = { ...parceiro };
  window.scrollTo({ top: 0 });
}

function escolherLogo(evento: Event) {
  logo.value = (evento.target as HTMLInputElement).files?.[0] ?? null;
}

async function carregar() {
  const dados = await ler<Marketing>(BASE);
  if (!dados) return;
  cupom.value = dados.cupom;
  parceiros.value = dados.parceiros;
  menus.value = dados.menus;
}

async function salvarCupom() {
  if (await enviar("PUT", `${BASE}/cupom`, cupom.value, "Cupom salvo.")) await carregar();
}

async function salvarParceiro() {
  const { id, ...dados } = edicao.value;
  if (logo.value) {
    const arquivo = await enviarArquivo("/api/admin/uploads/logo", logo.value, id ? { id } : {});
    if (!arquivo) return;
    dados.logo = arquivo;
  }
  const salvou = id
    ? await enviar("PUT", `${BASE}/parceiros/${id}`, dados, "Parceiro salvo.")
    : await enviar("POST", `${BASE}/parceiros`, dados, "Parceiro salvo.");
  if (!salvou) return;
  limparEdicao();
  await carregar();
}

async function alternar(parceiro: Parceiro) {
  if (await enviar("POST", `${BASE}/parceiros/${parceiro.id}/alternar`, undefined, "Parceiro atualizado.")) await carregar();
}

async function remover(parceiro: Parceiro) {
  if (!window.confirm(`Remover ${parceiro.nome}?`)) return;
  if (await enviar("DELETE", `${BASE}/parceiros/${parceiro.id}`, undefined, "Parceiro removido.")) await carregar();
}

async function salvarAjuda(menu: Menu) {
  await enviar("PUT", `${BASE}/ajuda/${menu.id}`, { texto: menu.texto }, "Texto de ajuda salvo.");
}

onMounted(carregar);
</script>

<style scoped>
.lista { margin-top: 1rem; }
.logo { max-width: 140px; max-height: 64px; margin: 0.5rem 0; object-fit: contain; }
</style>
