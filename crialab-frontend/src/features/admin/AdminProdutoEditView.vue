<template>
  <main class="miolo">
    <p v-if="!token">Redirecionando para o login...</p>
    <p v-else-if="carregando">Carregando o produto...</p>
    <p v-else-if="semAcesso" class="aviso" role="alert">Você não tem acesso a esta área.</p>
    <p v-else-if="naoEncontrado" class="aviso" role="alert">Produto não encontrado.</p>
    <p v-else-if="erro && !formulario" class="aviso" role="alert">
      {{ erro }}
      <button type="button" @click="carregar">Tentar de novo</button>
    </p>
    <div v-else-if="formulario" class="grade">
      <form class="cartao" @submit.prevent="salvar">
        <header>
          <p class="olho">Administração</p>
          <h1>{{ novo ? "Novo produto" : "Editar produto" }}</h1>
          <p class="intro">Cadastre a peça com preço, estoque, fotos, variações e personalização.</p>
        </header>
        <p v-if="ok" class="ok" role="status">{{ ok }}</p>
        <ul v-if="erros.length" class="erros" role="alert">
          <li v-for="item in erros" :key="item">{{ item }}</li>
        </ul>
        <div class="campos">
          <label>Título<input v-model="formulario.titulo" required /></label>
          <label>Categoria
            <select v-model="formulario.categoriaId">
              <option v-for="item in formulario.categorias" :key="item.id" :value="item.id">{{ item.nome }}</option>
            </select>
          </label>
          <label>Modalidade
            <select v-model="formulario.modalidadeId">
              <option v-for="item in formulario.modalidades" :key="item.id" :value="item.id">{{ item.nome }}</option>
            </select>
          </label>
          <label>Situação
            <select v-model="formulario.situacao">
              <option value="publicado">Publicado</option>
              <option value="pausado">Pausado</option>
            </select>
          </label>
          <label>Preço (R$)<input v-model.number="formulario.preco" type="number" min="0" step="0.01" /></label>
          <label>Preço comparativo<input v-model.number="formulario.precoComparativo" type="number" min="0" step="0.01" /></label>
          <label>Estoque<input v-model.number="formulario.estoque" type="number" min="0" /></label>
          <label>Mínimo<input v-model.number="formulario.minimo" type="number" min="0" /></label>
          <label>Material<input v-model="formulario.material" /></label>
          <label>Medidas<input v-model="formulario.medidas" /></label>
          <label>Peso (g)<input v-model.number="formulario.peso" type="number" min="0" step="0.01" /></label>
          <label>Prazo (dias)<input v-model.number="formulario.prazoDias" type="number" min="0" /></label>
        </div>
        <label>Descrição<textarea v-model="formulario.descricao" rows="5"></textarea></label>
        <div class="checks">
          <label><input v-model="formulario.oferta" type="checkbox" /> Oferta</label>
          <label><input v-model="formulario.maisVendido" type="checkbox" /> Mais vendido</label>
          <label><input v-model="formulario.personalizavel" type="checkbox" /> Personalizável</label>
          <label><input v-model="formulario.aVista" type="checkbox" /> À vista</label>
          <label><input v-model="formulario.comArquivo" type="checkbox" /> Com arquivo</label>
        </div>
        <section>
          <h2>Variações</h2>
          <article v-for="(eixo, indice) in formulario.variacoes" :key="eixo.id" class="bloco">
            <label>Nome<input v-model="eixo.nome" /></label>
            <label>Como mostrar
              <select v-model="eixo.tipo">
                <option value="texto">Botões de texto</option>
                <option value="cor">Amostra de cor</option>
              </select>
            </label>
            <label v-for="opcao in eixo.opcoes" :key="opcao.id">Opção<input v-model="opcao.nome" /></label>
            <button type="button" class="linha" @click="formulario.variacoes.splice(indice, 1)">Remover variação</button>
          </article>
          <button type="button" class="linha" @click="adicionarVariacao">+ Variação</button>
        </section>
        <section>
          <h2>Personalização</h2>
          <article v-for="(etapa, indice) in formulario.etapas" :key="etapa.id" class="bloco">
            <label>Nome<input v-model="etapa.nome" /></label>
            <label>Tipo
              <select v-model="etapa.tipo">
                <option value="texto">Texto</option>
                <option value="numero">Número</option>
                <option value="arquivo">Arquivo</option>
              </select>
            </label>
            <label>Acréscimo R$<input v-model.number="etapa.acresce" type="number" step="0.01" /></label>
            <button type="button" class="linha" @click="formulario.etapas.splice(indice, 1)">Remover etapa</button>
          </article>
          <button type="button" class="linha" @click="adicionarEtapa">+ Etapa</button>
        </section>
        <section>
          <h2>Fotos</h2>
          <div class="fotos">
            <article v-for="foto in formulario.fotos" :key="foto.id">
              <img :src="caminhoMidia(foto.arquivo)" :alt="foto.legenda" />
              <label>Legenda<input v-model="foto.legenda" /></label>
              <button type="button" class="linha" @click="removerFoto(foto.id)">Remover</button>
            </article>
            <article v-for="(foto, indice) in novas" :key="foto.arquivo">
              <img :src="foto.previa" alt="" />
              <button type="button" class="linha" @click="novas.splice(indice, 1)">Remover</button>
            </article>
          </div>
          <label>Novas fotos
            <input type="file" accept="image/*" multiple @change="escolherFotos" />
          </label>
        </section>
        <div class="acoes">
          <button class="botao" type="submit" :disabled="salvando">{{ salvando ? "Salvando..." : "Salvar" }}</button>
          <RouterLink class="linha" to="/admin/produtos">Cancelar</RouterLink>
        </div>
      </form>
      <aside class="cartao previa">
        <p class="olho">Prévia do card</p>
        <img v-if="fotoPrevia" :src="fotoPrevia" alt="" />
        <div v-else class="sem-foto">Sem foto</div>
        <p class="topo"><span>{{ nomeModalidade }}</span><span>{{ formulario.situacao }}</span></p>
        <h2>{{ formulario.titulo.trim() || "Título do produto" }}</h2>
        <p class="intro">{{ nomeCategoria }} · {{ quando(formulario.criadoEm) }}</p>
        <p><strong>{{ moeda(Number(formulario.preco) || 0) }}</strong> {{ formulario.modalidadeId === "personalizado" ? "Preço médio" : `Estoque ${formulario.estoque || 0}` }} · {{ formulario.vendas }} vendas</p>
        <p class="selos">
          <span v-if="formulario.oferta">Oferta</span>
          <span v-if="formulario.maisVendido">Mais vendido</span>
          <span v-if="formulario.aVista">À vista</span>
          <span v-if="formulario.personalizavel || formulario.modalidadeId === 'personalizado'">Personalizável</span>
        </p>
      </aside>
    </div>
  </main>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute, useRouter } from "vue-router";
import { caminhoMidia } from "../loja/home";
import { lerToken } from "../loja/sessao";
import { requisitar } from "../../shared/http";

interface Opcao { id: string; nome: string }
interface Foto { id: number; arquivo: string; legenda: string; ordem: number }
interface OpcaoVariacao { id: string; nome: string; hex: string }
interface Variacao { id: string; nome: string; tipo: string; opcoes: OpcaoVariacao[] }
interface Etapa { id: string; nome: string; tipo: string; acresce: number }
interface Formulario {
  id: string;
  titulo: string;
  descricao: string;
  categoriaId: string;
  modalidadeId: string;
  situacao: string;
  preco: number;
  precoComparativo: number;
  estoque: number;
  minimo: number;
  material: string;
  medidas: string;
  peso: number;
  prazoDias: number;
  oferta: boolean;
  maisVendido: boolean;
  personalizavel: boolean;
  aVista: boolean;
  comArquivo: boolean;
  sessao: string;
  criadoEm: string;
  vendas: number;
  fotos: Foto[];
  variacoes: Variacao[];
  etapas: Etapa[];
  categorias: Opcao[];
  modalidades: Opcao[];
}

const rota = useRoute();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const salvando = ref(false);
const semAcesso = ref(false);
const naoEncontrado = ref(false);
const erro = ref("");
const erros = ref<string[]>([]);
const ok = ref("");
const formulario = ref<Formulario | null>(null);
const novas = ref<{ arquivo: string; previa: string }[]>([]);
const novo = computed(() => rota.name === "admin-produto-novo");
const nomeCategoria = computed(() => formulario.value?.categorias.find((item) => item.id === formulario.value?.categoriaId)?.nome || "");
const nomeModalidade = computed(() => formulario.value?.modalidades.find((item) => item.id === formulario.value?.modalidadeId)?.nome || "");
const fotoPrevia = computed(() => novas.value[0]?.previa || (formulario.value?.fotos[0] ? caminhoMidia(formulario.value.fotos[0].arquivo) : ""));

function moeda(valor: number) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function quando(iso: string) {
  const [ano, mes, dia] = (iso || "").slice(0, 10).split("-");
  return dia && mes && ano ? `${dia}/${mes}/${ano}` : "";
}

function codigo(prefixo: string) {
  return `${prefixo}-${Math.random().toString(36).slice(2, 8)}`;
}

function adicionarVariacao() {
  formulario.value?.variacoes.push({ id: codigo("var"), nome: "Variação", tipo: "texto", opcoes: [{ id: codigo("opc"), nome: "Opção", hex: "#cccccc" }] });
}

function adicionarEtapa() {
  formulario.value?.etapas.push({ id: codigo("etp"), nome: "Etapa", tipo: "texto", acresce: 0 });
}

async function carregar() {
  erro.value = "";
  semAcesso.value = false;
  naoEncontrado.value = false;
  carregando.value = true;
  try {
    const caminho = novo.value ? "/api/admin/produtos/rascunho" : `/api/admin/produtos/${rota.params.id}`;
    const resposta = await requisitar(caminho, { headers: { Authorization: `Bearer ${lerToken()}` } });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return;
    }
    if (resposta.status === 403) {
      semAcesso.value = true;
      return;
    }
    if (resposta.status === 404) {
      naoEncontrado.value = true;
      return;
    }
    if (!resposta.ok) throw new Error("produto");
    formulario.value = (await resposta.json()) as Formulario;
  } catch {
    erro.value = "Não foi possível carregar o produto.";
  } finally {
    carregando.value = false;
  }
}

async function escolherFotos(evento: Event) {
  const campo = evento.target;
  if (!(campo instanceof HTMLInputElement)) return;
  erros.value = [];
  for (const arquivo of Array.from(campo.files ?? [])) {
    const corpo = new FormData();
    corpo.append("arquivo", arquivo);
    const resposta = await requisitar("/api/admin/uploads/foto", {
      method: "POST",
      headers: { Authorization: `Bearer ${lerToken()}` },
      body: corpo,
    }).catch(() => null);
    if (!resposta) {
      erros.value.push("Não foi possível enviar a foto. Confira a conexão e tente de novo.");
      continue;
    }
    if (!resposta.ok) {
      const json = (await resposta.json().catch(() => null)) as { erros?: string[] } | null;
      erros.value.push(json?.erros?.find((item) => item.trim()) || "Não foi possível enviar a foto.");
      continue;
    }
    const json = (await resposta.json()) as { arquivo?: string };
    if (json.arquivo) novas.value.push({ arquivo: json.arquivo, previa: URL.createObjectURL(arquivo) });
  }
  campo.value = "";
}

async function removerFoto(id: number) {
  if (!formulario.value) return;
  erros.value = [];
  const resposta = await requisitar(`/api/admin/produtos/${formulario.value.id}/fotos/${id}`, {
    method: "DELETE",
    headers: { Authorization: `Bearer ${lerToken()}` },
  });
  if (!resposta.ok) {
    erros.value = ["Não foi possível remover a foto."];
    return;
  }
  formulario.value.fotos = formulario.value.fotos.filter((foto) => foto.id !== id);
}

async function salvar() {
  if (!formulario.value) return;
  ok.value = "";
  erros.value = [];
  salvando.value = true;
  const atual = formulario.value;
  try {
    const resposta = await requisitar(`/api/admin/produtos/${atual.id}`, {
      method: "PUT",
      headers: { Authorization: `Bearer ${lerToken()}`, "Content-Type": "application/json" },
      body: JSON.stringify({
        titulo: atual.titulo,
        descricao: atual.descricao,
        categoriaId: atual.categoriaId,
        modalidadeId: atual.modalidadeId,
        situacao: atual.situacao,
        preco: atual.preco,
        precoComparativo: atual.precoComparativo,
        estoque: atual.estoque,
        minimo: atual.minimo,
        material: atual.material,
        medidas: atual.medidas,
        peso: atual.peso,
        prazoDias: atual.prazoDias,
        oferta: atual.oferta,
        maisVendido: atual.maisVendido,
        personalizavel: atual.personalizavel,
        aVista: atual.aVista,
        comArquivo: atual.comArquivo,
        fotos: atual.fotos.map((foto) => ({ id: foto.id, legenda: foto.legenda })),
        novasFotos: novas.value.map((foto) => foto.arquivo),
        variacoes: atual.variacoes,
        etapas: atual.etapas,
      }),
    });
    if (!resposta.ok) {
      const json = (await resposta.json().catch(() => null)) as { erros?: string[] } | null;
      erros.value = json?.erros?.filter((item) => item.trim()) ?? ["Não foi possível salvar o produto."];
      return;
    }
    await router.push("/admin/produtos");
  } catch {
    erros.value = ["Não foi possível salvar o produto."];
  } finally {
    salvando.value = false;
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
.miolo { width: min(1100px, calc(100% - 2rem)); margin: 0 auto; padding: 1.5rem 0 2.5rem; color: #1b2430; font-family: "Segoe UI", sans-serif; }
.grade { display: grid; grid-template-columns: 1fr 280px; gap: 1rem; align-items: start; }
.cartao { display: grid; gap: 0.8rem; padding: 1rem; border-radius: 18px; background: #fff; }
.campos, .fotos { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 180px), 1fr)); gap: 0.7rem; }
.olho { margin: 0; color: #c65a12; font-weight: 800; }
h1, h2 { margin: 0.15rem 0 0; }
.intro { color: #5c6b7a; }
label { display: grid; min-width: 0; gap: 0.3rem; font-weight: 700; }
input, select, textarea { box-sizing: border-box; width: 100%; min-width: 0; min-height: 44px; padding: 0.45rem 0.7rem; border: 1px solid #eadfce; border-radius: 12px; font: inherit; }
textarea { min-height: 120px; }
.checks, .acoes, .selos, .topo { display: flex; flex-wrap: wrap; gap: 0.6rem; align-items: center; }
.checks label { display: flex; align-items: center; gap: 0.4rem; }
.checks input { width: auto; min-height: auto; }
.bloco { display: grid; gap: 0.5rem; margin: 0.5rem 0; padding: 0.7rem; border-radius: 12px; background: #f7f4ee; }
img, .sem-foto { width: 100%; height: 140px; object-fit: cover; border-radius: 12px; background: #f7f4ee; }
.sem-foto { display: grid; place-items: center; color: #5c6b7a; }
.botao, .linha { display: inline-flex; align-items: center; min-height: 44px; border: 0; border-radius: 999px; padding: 0 1rem; font: inherit; font-weight: 800; cursor: pointer; text-decoration: none; }
.botao { background: #e8772a; color: #fff; }
.linha { background: transparent; color: #0f6e6e; }
.aviso, .erros { color: #9b2c2c; }
.ok { color: #0f6e6e; font-weight: 800; }
button:disabled { opacity: 0.7; }
@media (max-width: 800px) { .grade { grid-template-columns: minmax(0, 1fr); } }
</style>
