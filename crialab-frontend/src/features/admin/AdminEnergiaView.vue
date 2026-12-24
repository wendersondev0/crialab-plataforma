<template>
  <AdminQuadro titulo="Energia" intro="Confirme o preço do kWh e feche o consumo do mês atual." :estado="estado" :abas="abas" @recarregar="carregar">
    <form class="adm-cartao" @submit.prevent="confirmarPreco">
      <h2>1. Preço do kWh</h2>
      <div class="adm-form">
        <label>Preço (R$)<input v-model.number="preco" type="number" min="0.0001" step="0.0001" required /></label>
        <button class="adm-linha" :disabled="estado.agindo">Confirmar preço</button>
      </div>
    </form>
    <form class="adm-cartao" @submit.prevent="fechar">
      <h2>2. Consumo por máquina</h2>
      <p class="adm-discreto">Sem custo informado, o valor é kWh × preço. Sem energia por minuto, ela é calculada pelos watts.</p>
      <fieldset v-for="linha in linhas" :key="linha.maquinaId">
        <legend>{{ linha.nome }}</legend>
        <div class="adm-form">
          <label>kWh do mês<input v-model.number="linha.kwh" type="number" min="0" step="0.01" /></label>
          <label>Watts<input v-model.number="linha.watts" type="number" min="0" step="0.1" /></label>
          <label>Custo (R$)<input v-model.number="linha.custo" type="number" min="0" step="0.01" /></label>
          <label>Energia por minuto (R$)<input v-model.number="linha.energiaPorMinuto" type="number" min="0" step="0.000001" /></label>
        </div>
      </fieldset>
      <button class="adm-botao" :disabled="estado.agindo || !confirmado">Fechar mês ({{ moeda(total) }})</button>
      <p v-if="!confirmado" class="adm-discreto">Confirme o preço do kWh para liberar o fechamento.</p>
    </form>
    <h2>Últimos fechamentos</h2>
    <p v-if="!historico.length" class="adm-vazio">Nenhum fechamento ainda.</p>
    <div v-else class="adm-tabela">
      <table>
        <thead><tr><th>Mês</th><th class="valor">kWh</th><th class="valor">Tarifa</th><th class="valor">Valor</th><th>Notas</th></tr></thead>
        <tbody><tr v-for="item in historico" :key="item.id"><td>{{ competenciaBr(item.competencia) }}</td><td class="valor">{{ numero(item.kwhTotal, 2) }}</td><td class="valor">{{ numero(item.tarifa, 4) }}</td><td class="valor">{{ moeda(item.valor) }}</td><td>{{ item.notas }}</td></tr></tbody>
      </table>
    </div>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { competenciaBr, moeda, numero } from "../../shared/formato";
import AdminQuadro from "./AdminQuadro.vue";
import { useAbasFinanceiro } from "./financeiro";
import { useAdmin } from "./useAdmin";

interface Energia {
  precoKwh: number;
  maquinas: { id: string; nome: string; watts: number; energiaPorMinuto: number }[];
  historico: { id: string; competencia: string; kwhTotal: number; tarifa: number; valor: number; notas: string }[];
}

const BASE = "/api/admin/energia";
const { estado, ler, enviar } = useAdmin();
const { abas } = useAbasFinanceiro();
const preco = ref(0);
const confirmado = ref(false);
const linhas = ref<{ maquinaId: string; nome: string; kwh: number; watts: number; custo: number; energiaPorMinuto: number }[]>([]);
const historico = ref<Energia["historico"]>([]);
const total = computed(() => linhas.value.reduce((soma, linha) => soma + (linha.custo > 0 ? linha.custo : linha.kwh * preco.value), 0));

async function carregar() {
  const dados = await ler<Energia>(BASE);
  if (!dados) return;
  preco.value = dados.precoKwh;
  historico.value = dados.historico;
  linhas.value = dados.maquinas.map(({ id, ...maquina }) => ({ ...maquina, maquinaId: id, kwh: 0, custo: 0 }));
}

async function confirmarPreco() {
  confirmado.value = await enviar("PUT", `${BASE}/preco`, { preco: preco.value }, "Preço do kWh confirmado.");
}

async function fechar() {
  if (!window.confirm(`Fechar a energia deste mês em ${moeda(total.value)}?`)) return;
  if (!(await enviar("POST", `${BASE}/fechar`, { linhas: linhas.value }, "Fechamento de energia salvo."))) return;
  confirmado.value = false;
  await carregar();
}

onMounted(carregar);
</script>

<style scoped>
fieldset { margin: 0.8rem 0; border: 1px solid #eadfce; border-radius: 12px; }
legend { font-weight: 800; }
</style>
