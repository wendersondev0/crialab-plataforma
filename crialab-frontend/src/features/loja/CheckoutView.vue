<template>
  <div class="miolo">
    <header class="cabeca-pagina"><h1>Finalizar pedido</h1></header>

    <EstadoVazio v-if="!token" titulo="Entre para finalizar" texto="Sua conta guarda o endereço e mostra o andamento do pedido. O carrinho continua salvo.">
      <RouterLink class="botao" :to="{ path: '/conta/entrar', query: { returnUrl: '/checkout' } }">Entrar</RouterLink>
      <RouterLink class="botao-linha" :to="{ path: '/conta/cadastrar', query: { returnUrl: '/checkout' } }">Criar conta</RouterLink>
    </EstadoVazio>

    <EstadoVazio v-else-if="!carrinho.itens.length" titulo="Seu carrinho está vazio" texto="Escolha uma peça para continuar.">
      <RouterLink class="botao" to="/produtos">Ver as peças</RouterLink>
    </EstadoVazio>

    <template v-else>
      <p v-if="!conectado" class="aviso-erro" role="status">Sem conexão com a loja. O pedido precisa de rede para calcular o frete e ser gravado. Seu carrinho continua salvo.</p>
      <AvisoErro v-if="erroRede" :texto="erroRede" @tentar="falhaConfirmacao ? confirmar() : cotar('cotar')" />

      <form class="colunas" @submit.prevent="confirmar">
        <div class="etapas">
          <section>
            <h2>Entrega</h2>
            <label v-if="enderecos.length" class="campo">
              Endereço salvo
              <select v-model="enderecoSalvo" @change="usarEndereco">
                <option value="">Digitar outro endereço</option>
                <option v-for="item in enderecos" :key="item.id" :value="item.id">{{ item.rotulo }} · {{ item.linha }}</option>
              </select>
            </label>
            <label class="campo cep">
              CEP
              <input :value="cep" type="text" inputmode="numeric" maxlength="9" autocomplete="postal-code" placeholder="00000-000" @input="digitarCep" />
            </label>
            <label class="campo">
              Endereço completo
              <textarea v-model="endereco" rows="2" autocomplete="street-address" placeholder="Rua, número, complemento, bairro e cidade"></textarea>
            </label>
            <fieldset v-if="dados?.opcoes.length">
              <legend>Como você quer receber?</legend>
              <label v-for="opcao in dados.opcoes" :key="opcao.id" class="escolha">
                <input v-model="freteId" type="radio" name="frete" :value="opcao.id" @change="cotar('cotar')" />
                <span><strong>{{ opcao.nome }}</strong><small>Chega em {{ diasUteis(opcao.dias) }}<template v-if="opcao.descricao">. {{ opcao.descricao }}</template></small></span>
                <strong>{{ textoPrecoFrete(opcao.preco) }}</strong>
              </label>
            </fieldset>
            <p v-else-if="dados?.erroFrete && cepCompleto(cep)" class="erro-campo" role="alert">{{ dados.erroFrete }}</p>
            <p v-else class="discreto">Digite o CEP para ver as opções de entrega.</p>
          </section>

          <section>
            <h2>Pagamento</h2>
            <fieldset>
              <legend class="so-leitor">Forma de pagamento</legend>
              <label v-for="opcao in FORMAS" :key="opcao.id" class="escolha">
                <input v-model="forma" type="radio" name="forma" :value="opcao.id" @change="cotar('cotar')" />
                <span><strong>{{ opcao.nome }}</strong><small>{{ opcao.texto }}</small></span>
                <component :is="opcao.icone" :size="24" aria-hidden="true" />
              </label>
            </fieldset>
          </section>
        </div>

        <aside class="cartao resumo">
          <h2>Seu pedido</h2>
          <ul class="itens">
            <li v-for="(item, indice) in linhas" :key="`${item.produtoId}-${indice}`">
              <span>
                <strong>{{ item.quantidade }}x {{ item.titulo }}</strong>
                <small v-if="item.detalhes">{{ item.detalhes }}</small>
              </span>
              <span v-if="item.totalLinha !== null">{{ moeda(item.totalLinha) }}</span>
            </li>
          </ul>

          <div class="cupom">
            <label for="cupom">Cupom de desconto</label>
            <input id="cupom" v-model="cupom" type="text" autocomplete="off" :aria-invalid="cupomRecusado" @input="cupomConferido = false" @keydown.enter.prevent="aplicarCupom" />
            <button class="botao-linha" type="button" :disabled="ocupado" @click="aplicarCupom">Aplicar</button>
            <p v-if="cupomRecusado" class="erro-campo" role="alert">Esse cupom não vale para este pedido. Confira o código e a validade.</p>
          </div>

          <dl v-if="dados" :class="{ atualizando: carregando }" aria-live="polite">
            <div><dt>Subtotal</dt><dd>{{ moeda(dados.subtotal) }}</dd></div>
            <div v-if="dados.descontoCupom > 0" class="ganho"><dt>Cupom</dt><dd>− {{ moeda(dados.descontoCupom) }}</dd></div>
            <div v-if="dados.descontoAVista > 0" class="ganho"><dt>Desconto à vista</dt><dd>− {{ moeda(dados.descontoAVista) }}</dd></div>
            <div><dt>Frete{{ dados.freteNome ? ` (${dados.freteNome})` : "" }}</dt><dd>{{ dados.opcoes.length ? textoPrecoFrete(dados.freteCobrado) : "Informe o CEP" }}</dd></div>
            <div class="total"><dt>Total</dt><dd>{{ moeda(dados.total) }}</dd></div>
          </dl>
          <p v-if="dados && dados.subtotal < dados.freteGratisAPartir" class="incentivo">
            Faltam {{ moeda(dados.freteGratisAPartir - dados.subtotal) }} em peças para o frete grátis.
          </p>

          <ul v-if="erros.length" class="aviso-erro" role="alert">
            <li v-for="erro in erros" :key="erro">{{ erro }}</li>
          </ul>
          <button class="botao" type="submit" :disabled="ocupado">{{ enviando ? "Gravando o pedido..." : "Confirmar pedido" }}</button>
          <p class="discreto seguro"><ShieldCheck :size="18" aria-hidden="true" />Não guardamos dados de cartão.</p>
        </aside>
      </form>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { RouterLink, useRouter } from "vue-router";
import { Barcode, CreditCard, QrCode, ShieldCheck } from "@lucide/vue";
import AvisoErro from "./AvisoErro.vue";
import EstadoVazio from "./EstadoVazio.vue";
import { moeda } from "./home";
import { useCarrinho } from "./carrinho";
import { lerToken } from "./favoritos";
import { cepCompleto, diasUteis, mascaraCep } from "../../shared/formato";
import { requisitar } from "../../shared/http";
import { conectado } from "../../shared/rede";

interface ItemCotacao {
  produtoId: string;
  titulo: string;
  precoUnitario: number;
  quantidade: number;
  detalhes: string | null;
  totalLinha: number;
}

interface OpcaoCotacao {
  id: string;
  nome: string;
  preco: number;
  dias: number;
  descricao: string | null;
}

interface EnderecoSalvo {
  id: string;
  rotulo: string;
  linha: string;
  cep: string;
}

interface Cotacao {
  subtotal: number;
  descontoCupom: number;
  descontoAVista: number;
  freteCobrado: number;
  freteNome: string;
  freteId: string;
  freteGratisAPartir: number;
  total: number;
  erroFrete: string | null;
  erros: string[];
  itens: ItemCotacao[];
  opcoes: OpcaoCotacao[];
  pedidoId?: string | null;
}

const FORMAS = [
  { id: "pix", nome: "Pix", texto: "Com desconto à vista", icone: QrCode },
  { id: "boleto", nome: "Boleto", texto: "Com desconto à vista", icone: Barcode },
  { id: "cartao", nome: "Cartão", texto: "Sem o desconto à vista", icone: CreditCard },
];
const carrinho = useCarrinho();
const router = useRouter();
const token = ref(lerToken());
const carregando = ref(false);
const enviando = ref(false);
const falhaConfirmacao = ref(false);
const erroRede = ref("");
const erros = ref<string[]>([]);
const dados = ref<Cotacao | null>(null);
const endereco = ref("");
const cep = ref("");
const enderecos = ref<EnderecoSalvo[]>([]);
const enderecoSalvo = ref("");
const cupom = ref("");
const forma = ref("pix");
const freteId = ref("pac");
const cupomConferido = ref(false);
const cupomRecusado = computed(() => cupomConferido.value && !!cupom.value.trim() && dados.value?.descontoCupom === 0);
const ocupado = computed(() => carregando.value || enviando.value || !conectado.value);
let consulta = 0;

const linhas = computed(() => {
  if (dados.value) return dados.value.itens.map((item) => ({ ...item, precoUnitario: item.precoUnitario as number | null, totalLinha: item.totalLinha as number | null }));
  return carrinho.itens.map((item) => ({
    produtoId: item.produtoId,
    titulo: item.titulo,
    precoUnitario: null as number | null,
    quantidade: item.quantidade,
    detalhes: item.detalhes,
    totalLinha: null as number | null,
  }));
});

function textoPrecoFrete(preco: number) {
  return preco === 0 ? "Grátis" : moeda(preco);
}

function digitarCep(evento: Event) {
  if (!(evento.target instanceof HTMLInputElement)) return;
  enderecoSalvo.value = "";
  cep.value = mascaraCep(evento.target.value);
  evento.target.value = cep.value;
  if (cepCompleto(cep.value)) void cotar("cotar");
}

function usarEndereco() {
  const escolhido = enderecos.value.find((item) => item.id === enderecoSalvo.value);
  if (!escolhido) return;
  endereco.value = escolhido.linha;
  cep.value = mascaraCep(escolhido.cep);
  void cotar("cotar");
}

async function carregarEnderecos() {
  const resposta = await requisitar("/api/conta/enderecos", { headers: { Authorization: `Bearer ${lerToken()}` } }).catch(() => null);
  if (!resposta?.ok) return;
  const corpo = (await resposta.json()) as { itens?: EnderecoSalvo[] };
  enderecos.value = corpo.itens ?? [];
  if (!enderecos.value.length || endereco.value || cep.value) return;
  enderecoSalvo.value = enderecos.value[0].id;
  usarEndereco();
}

async function aplicarCupom() {
  await cotar("cotar");
  cupomConferido.value = !erroRede.value;
}

async function cotar(acao: "cotar" | "finalizar") {
  erroRede.value = "";
  falhaConfirmacao.value = false;
  erros.value = [];
  token.value = lerToken();
  if (!token.value || !carrinho.itens.length) return;
  const atual = ++consulta;
  carregando.value = true;
  try {
    const resposta = await requisitar("/api/loja/checkout/cotacao", {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token.value}`,
      },
      body: JSON.stringify({
        itens: carrinho.itens,
        cep: cep.value,
        cupom: cupom.value,
        freteId: freteId.value,
        endereco: endereco.value,
        forma: forma.value,
        acao,
        total: 0,
      }),
    });
    if (resposta.status === 401) {
      token.value = null;
      return;
    }
    if (resposta.status === 404) {
      erroRede.value = "Não encontrei essa peça.";
      return;
    }
    if (!resposta.ok) throw new Error("cotacao");
    const corpo = (await resposta.json()) as Cotacao;
    if (atual !== consulta) return;
    dados.value = corpo;
    freteId.value = corpo.freteId || freteId.value;
    if (acao === "finalizar") erros.value = corpo.erros ?? [];
  } catch {
    if (atual === consulta) erroRede.value = "Não foi possível calcular o pedido.";
  } finally {
    if (atual === consulta) carregando.value = false;
  }
}

async function confirmar() {
  erroRede.value = "";
  falhaConfirmacao.value = false;
  erros.value = [];
  token.value = lerToken();
  if (!token.value || !carrinho.itens.length) return;
  enviando.value = true;
  try {
    const resposta = await requisitar("/api/loja/checkout/pedidos", {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${token.value}`,
      },
      body: JSON.stringify({
        itens: carrinho.itens,
        cep: cep.value,
        cupom: cupom.value,
        freteId: freteId.value,
        endereco: endereco.value,
        forma: forma.value,
        acao: "finalizar",
        total: 0,
      }),
    });
    if (resposta.status === 401) {
      token.value = null;
      return;
    }
    if (resposta.status === 404) {
      erroRede.value = "Não encontrei essa peça.";
      return;
    }
    if (!resposta.ok) throw new Error("pedido");
    const corpo = (await resposta.json()) as Cotacao;
    dados.value = corpo;
    freteId.value = corpo.freteId || freteId.value;
    erros.value = corpo.erros ?? [];
    if (corpo.pedidoId && erros.value.length === 0) {
      carrinho.limpar();
      await router.push({ path: `/recibo/${corpo.pedidoId}`, query: { novo: "1" } });
    }
  } catch {
    falhaConfirmacao.value = true;
    erroRede.value = "Não foi possível confirmar o pedido.";
  } finally {
    enviando.value = false;
  }
}

function iniciar() {
  if (!token.value || !carrinho.itens.length) return;
  void cotar("cotar");
  void carregarEnderecos();
}

iniciar();
watch(conectado, (voltou) => {
  if (voltou) iniciar();
});
</script>

<style scoped>
.colunas,
.etapas,
.etapas section,
.resumo {
  display: grid;
  gap: 1.1rem;
  align-content: start;
}

.colunas {
  gap: 2rem;
}

.etapas {
  gap: 2.5rem;
  min-width: 0;
}

.aviso-erro {
  margin-bottom: 1.25rem;
}

.cep {
  max-width: 12rem;
}

fieldset {
  display: grid;
  gap: 0.6rem;
  min-width: 0;
  margin: 0;
  padding: 0;
  border: 0;
}

legend {
  margin-bottom: 0.6rem;
  padding: 0;
  font-weight: 600;
}

.escolha {
  display: grid;
  grid-template-columns: auto 1fr auto;
  gap: 0.9rem;
  align-items: center;
  min-height: 64px;
  padding: 0.7rem 1rem;
  border: 1px solid var(--linha-campo);
  border-radius: var(--raio);
  cursor: pointer;
}

.escolha:hover {
  background: var(--fundo-suave);
}

.escolha:has(input:checked) {
  border-color: var(--acao);
  background: var(--laranja-claro);
  box-shadow: inset 0 0 0 1px var(--acao);
}

.escolha:has(input:focus-visible) {
  outline: 3px solid var(--verde);
  outline-offset: 2px;
}

.escolha strong {
  font-weight: 650;
}

small {
  display: block;
  color: var(--tinta-suave);
  font-size: 0.9rem;
}

.itens {
  display: grid;
  gap: 0.75rem;
  margin: 0;
  padding: 0;
  list-style: none;
}

.itens li,
dl div {
  display: flex;
  gap: 1rem;
  justify-content: space-between;
}

.itens strong {
  font-weight: 600;
}

.cupom {
  display: grid;
  grid-template-columns: 1fr auto;
  gap: 0.35rem 0.5rem;
  padding: 1rem 0;
  border-block: 1px solid var(--linha);
}

.cupom label,
.cupom p {
  grid-column: 1 / -1;
  font-weight: 600;
}

dl {
  display: grid;
  gap: 0.5rem;
  margin: 0;
  transition: opacity 0.2s;
}

.atualizando {
  opacity: 0.5;
}

dd {
  margin: 0;
  text-align: right;
  font-variant-numeric: tabular-nums;
}

.ganho {
  color: var(--verde);
  font-weight: 600;
}

.total {
  align-items: baseline;
  padding-top: 0.75rem;
  border-top: 1px solid var(--linha);
  font-family: var(--fonte-titulo);
  font-size: 1.15rem;
  font-weight: 700;
}

.total dd {
  font-size: 1.7rem;
}

.incentivo {
  padding: 0.7rem 0.9rem;
  border-radius: var(--raio-campo);
  background: var(--verde-claro);
  color: var(--verde-escuro);
  font-weight: 550;
}

.resumo .aviso-erro {
  margin: 0;
}

.seguro {
  display: flex;
  gap: 0.4rem;
  align-items: center;
  justify-content: center;
  font-size: 0.9rem;
}

@media (min-width: 900px) {
  .colunas {
    grid-template-columns: minmax(0, 1fr) 400px;
    gap: 3.5rem;
    align-items: start;
  }

  .resumo {
    position: sticky;
    top: 100px;
  }
}
</style>
