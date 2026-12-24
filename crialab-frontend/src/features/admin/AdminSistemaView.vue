<template>
  <AdminQuadro titulo="Sistema" intro="Dados da loja, regras de venda, frete e configuração." :estado="estado" :abas="abas" @recarregar="carregar">
    <template v-if="dados">
      <ul v-if="dados.avisos.length" class="adm-aviso"><li v-for="aviso in dados.avisos" :key="aviso">{{ aviso }}</li></ul>

      <form v-if="aba === 'loja'" class="adm-cartao" @submit.prevent="salvar('loja', dados.loja, 'Dados da loja salvos.')">
        <div class="adm-form"><label v-for="(rotulo, campo) in CAMPOS_LOJA" :key="campo">{{ rotulo }}<input v-model="dados.loja[campo]" :required="campo === 'nome'" /></label></div>
        <button class="adm-botao" :disabled="estado.agindo">Salvar dados</button>
      </form>

      <form v-else-if="aba === 'vendas'" class="adm-cartao" @submit.prevent="salvar('vendas', dados.vendas, 'Regras de venda salvas. Pedidos antigos não mudam.')">
        <div class="adm-form">
          <label>Frete grátis a partir de (R$)<input v-model.number="dados.vendas.freteGratisAPartir" type="number" min="0" step="0.01" required /></label>
          <label>Desconto à vista (%)<input v-model.number="dados.vendas.descontoAVista" type="number" min="0" max="90" step="0.1" required /></label>
          <label>Parcelas<input v-model.number="dados.vendas.parcelas" type="number" min="1" max="12" required /></label>
          <label>Taxa de falha (%)<input v-model.number="dados.vendas.taxaFalha" type="number" min="0" max="50" step="0.1" required /></label>
          <label>Frete do canal (R$)<input v-model.number="dados.vendas.freteCanal" type="number" min="0" step="0.01" required /></label>
          <label class="marca"><input v-model="dados.vendas.repassarFrete" type="checkbox" />Repassar frete do canal</label>
        </div>
        <button class="adm-botao" :disabled="estado.agindo">Salvar regras</button>
      </form>

      <template v-else-if="aba === 'frete'">
        <form class="adm-cartao" @submit.prevent="cotar">
          <h2>Testar um CEP</h2>
          <div class="adm-form"><label>CEP<input v-model="cep" inputmode="numeric" placeholder="29260-000" required /></label><button class="adm-linha">Cotar</button></div>
          <p v-if="cotacao?.erro" class="adm-aviso">{{ cotacao.erro }}</p>
          <ul v-else-if="cotacao"><li v-for="opcao in cotacao.opcoes" :key="opcao.id">{{ opcao.nome }}: {{ moeda(opcao.preco) }}, {{ opcao.dias }} dia(s)</li></ul>
        </form>
        <form @submit.prevent="salvar('faixas', dados.faixas, 'Faixas de CEP salvas.')">
          <h2>Faixas de CEP</h2>
          <p class="adm-discreto">Use os 5 primeiros dígitos do CEP. Quando duas faixas servem, vale a mais estreita.</p>
          <fieldset v-for="(faixa, indice) in dados.faixas" :key="indice" class="adm-cartao">
            <legend>{{ String(faixa.de).padStart(5, "0") }} a {{ String(faixa.ate).padStart(5, "0") }}</legend>
            <div class="adm-form">
              <label>De<input v-model.number="faixa.de" type="number" min="0" max="99999" required /></label>
              <label>Até<input v-model.number="faixa.ate" type="number" min="0" max="99999" required /></label>
              <label>PAC (R$)<input v-model.number="faixa.pac" type="number" min="0" step="0.01" required /></label>
              <label>PAC (dias)<input v-model.number="faixa.pacDias" type="number" min="1" required /></label>
              <label>SEDEX (R$)<input v-model.number="faixa.sedex" type="number" min="0" step="0.01" required /></label>
              <label>SEDEX (dias)<input v-model.number="faixa.sedexDias" type="number" min="1" required /></label>
              <label class="marca"><input v-model="faixa.entregaLocal" type="checkbox" />Entrega local</label>
              <template v-if="faixa.entregaLocal">
                <label>Entrega local (R$)<input v-model.number="faixa.entregaLocalPreco" type="number" min="0" step="0.01" /></label>
                <label>Entrega local (dias)<input v-model.number="faixa.entregaLocalDias" type="number" min="1" /></label>
                <label>Descrição<input v-model="faixa.entregaLocalDescricao" /></label>
              </template>
            </div>
            <button class="adm-linha perigo" type="button" @click="dados.faixas.splice(indice, 1)">Remover faixa</button>
          </fieldset>
          <div class="adm-acoes"><button class="adm-linha" type="button" @click="dados.faixas.push({ ...FAIXA_NOVA })">Nova faixa</button><button class="adm-botao" :disabled="estado.agindo">Salvar faixas</button></div>
        </form>
      </template>

      <template v-else-if="aba === 'site'">
        <section v-for="grupo in publicaveis" :key="grupo.id">
          <h2>{{ grupo.nome }} · {{ grupo.itens.filter((item) => item.podeAparecer).length }} na loja</h2>
          <p v-if="!grupo.itens.length" class="adm-vazio">Nada cadastrado.</p>
          <div v-for="item in grupo.itens" :key="item.id" class="adm-saldo">
            <span>{{ item.nome }}</span>
            <button class="adm-linha acao" :disabled="estado.agindo" @click="alternar(grupo.url, item.id)">{{ item.podeAparecer ? "Ocultar" : "Publicar" }}</button>
          </div>
        </section>
      </template>

      <template v-else>
        <section class="adm-cartao">
          <h2>Tipos de insumo</h2>
          <div v-for="tipo in dados.tiposInsumo" :key="tipo.id" class="adm-saldo"><span>{{ tipo.nome }}</span><button class="adm-linha perigo acao" :disabled="estado.agindo" @click="removerTipo(tipo)">Remover</button></div>
          <form class="adm-form" @submit.prevent="criarTipo"><label>Novo tipo<input v-model="tipoNovo" required maxlength="60" /></label><button class="adm-linha" :disabled="estado.agindo">Adicionar</button></form>
        </section>
        <section class="adm-cartao">
          <h2>Parâmetros de custo</h2>
          <form v-for="item in dados.parametros" :key="item.id" class="adm-form" @submit.prevent="salvar(`parametros/${item.id}`, item, 'Parâmetro de custo atualizado.')">
            <label>{{ item.nome }} ({{ item.unidade }})<input v-model.number="item.preco" type="number" min="0" step="0.0001" required /></label>
            <label class="marca"><input v-model="item.travado" type="checkbox" />Travado</label><button class="adm-linha" :disabled="estado.agindo">Salvar</button>
          </form>
        </section>
        <section class="adm-cartao">
          <h2>Margens por canal</h2>
          <form v-for="item in dados.margens" :key="item.id" class="adm-form" @submit.prevent="salvar(`margens/${item.id}`, item, 'Margem atualizada.')">
            <label>{{ item.nome }} (%)<input v-model.number="item.percentual" type="number" min="0" max="95" step="0.1" required /></label>
            <label class="marca"><input v-model="item.ativo" type="checkbox" />Ativa</label><button class="adm-linha" :disabled="estado.agindo">Salvar</button>
          </form>
        </section>
        <p v-if="podeRestaurar" class="adm-acoes"><AdminRestaurar :ocupado="estado.agindo" :enviar="enviar" /></p>
      </template>
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { useRoute } from "vue-router";
import { moeda } from "../../shared/formato";
import AdminQuadro from "./AdminQuadro.vue";
import AdminRestaurar from "./AdminRestaurar.vue";
import { useAdmin } from "./useAdmin";

const CAMPOS_LOJA = {
  nome: "Nome", cnpj: "CNPJ", email: "E-mail", telefone: "Telefone", whatsapp: "WhatsApp", site: "Site", endereco: "Endereço", horario: "Horário",
  instagram: "Instagram", tiktok: "TikTok", youtube: "YouTube", shopee: "Shopee", mercadoLivre: "Mercado Livre",
};
const FAIXA_NOVA = { de: 0, ate: 0, pac: 0, pacDias: 5, sedex: 0, sedexDias: 2, entregaLocal: false, entregaLocalPreco: 0, entregaLocalDias: 1, entregaLocalDescricao: "" };
const ABAS = { loja: "Loja", vendas: "Vendas", frete: "Frete", site: "Site", avancado: "Avançado" };

interface Publicavel { id: string; nome: string; podeAparecer: boolean }
interface Sistema {
  loja: Record<keyof typeof CAMPOS_LOJA, string>;
  vendas: { freteGratisAPartir: number; descontoAVista: number; parcelas: number; taxaFalha: number; freteCanal: number; repassarFrete: boolean };
  faixas: (typeof FAIXA_NOVA)[];
  tiposInsumo: { id: number; nome: string }[];
  parametros: { id: string; nome: string; unidade: string; preco: number; travado: boolean }[];
  margens: { id: string; nome: string; percentual: number; ativo: boolean }[];
  depoimentos: Publicavel[]; parceiros: Publicavel[]; avisos: string[];
}

const BASE = "/api/admin/sistema";
const rota = useRoute();
const { estado, ler, enviar } = useAdmin();
const dados = ref<Sistema | null>(null);
const podeRestaurar = ref(false);
const cep = ref("");
const cotacao = ref<{ erro: string | null; opcoes: { id: string; nome: string; preco: number; dias: number }[] } | null>(null);
const tipoNovo = ref("");
const aba = computed(() => (String(rota.query.aba) in ABAS ? String(rota.query.aba) : "loja"));
const abas = computed(() => Object.entries(ABAS).map(([id, nome]) => ({ nome, para: { query: { aba: id } }, ativa: aba.value === id })));
const publicaveis = computed(() => [
  { id: "depoimentos", nome: "Depoimentos", url: "/api/admin/atendimento/depoimentos", itens: dados.value?.depoimentos ?? [] },
  { id: "parceiros", nome: "Parceiros", url: "/api/admin/marketing/parceiros", itens: dados.value?.parceiros ?? [] },
]);

async function carregar() {
  const corpo = await ler<{ dados: Sistema; podeRestaurar: boolean }>(BASE);
  if (!corpo) return;
  dados.value = corpo.dados;
  podeRestaurar.value = corpo.podeRestaurar;
}

async function salvar(caminho: string, corpo: unknown, mensagem: string) {
  if (await enviar("PUT", `${BASE}/${caminho}`, corpo, mensagem)) await carregar();
}

async function cotar() {
  cotacao.value = await ler(`${BASE}/cotar?cep=${encodeURIComponent(cep.value)}`);
}

async function alternar(url: string, id: string) {
  if (await enviar("POST", `${url}/${id}/alternar`, undefined, "Publicação atualizada.")) await carregar();
}

async function criarTipo() {
  if (!(await enviar("POST", `${BASE}/tipos-insumo`, { nome: tipoNovo.value }, "Tipo de insumo adicionado."))) return;
  tipoNovo.value = "";
  await carregar();
}

async function removerTipo(tipo: { id: number; nome: string }) {
  if (!window.confirm(`Remover ${tipo.nome} da lista?`)) return;
  if (await enviar("DELETE", `${BASE}/tipos-insumo/${tipo.id}`, undefined, "Tipo removido da lista.")) await carregar();
}

onMounted(carregar);
</script>

<style scoped>
.acao { padding: 0 1rem; }
legend { font-weight: 800; }
</style>
