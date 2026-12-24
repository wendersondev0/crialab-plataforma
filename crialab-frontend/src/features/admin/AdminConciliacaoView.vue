<template>
  <AdminQuadro titulo="Conciliação" intro="Compara a aba atual com o histórico dos primeiros meses lançados." :estado="estado" :abas="abas" @recarregar="carregar">
    <template v-if="dados">
      <p>Meses: {{ dados.meses.map(competenciaBr).join(", ") }}</p>
      <div class="adm-tabela">
        <table>
          <thead><tr><th>Medida</th><th class="valor">Aba</th><th class="valor">Histórico</th><th class="valor">Diferença</th></tr></thead>
          <tbody>
            <tr v-for="linha in LINHAS" :key="linha.id">
              <td>{{ linha.nome }}</td>
              <td class="valor">{{ linha.formato(dados.aba[linha.id]) }}</td>
              <td class="valor">{{ linha.formato(dados.historico[linha.id]) }}</td>
              <td class="valor">{{ linha.formato(dados.aba[linha.id] - dados.historico[linha.id]) }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { onMounted, ref } from "vue";
import { competenciaBr, moeda, numero } from "../../shared/formato";
import AdminQuadro from "./AdminQuadro.vue";
import { useAbasFinanceiro } from "./financeiro";
import { useAdmin } from "./useAdmin";

interface Lado { medianaPla: number; medianaPetg: number; quantidade: number; receita: number; despesa: number }

const LINHAS: { id: keyof Lado; nome: string; formato: (valor: number) => string }[] = [
  { id: "medianaPla", nome: "Mediana do PLA por kg", formato: moeda },
  { id: "medianaPetg", nome: "Mediana do PETG por kg", formato: moeda },
  { id: "quantidade", nome: "Quantidade vendida", formato: (valor) => numero(valor, 2) },
  { id: "receita", nome: "Receita", formato: moeda },
  { id: "despesa", nome: "Despesa e investimento", formato: moeda },
];
const { estado, ler } = useAdmin();
const { abas } = useAbasFinanceiro();
const dados = ref<{ meses: string[]; aba: Lado; historico: Lado } | null>(null);

async function carregar() {
  dados.value = await ler("/api/admin/financeiro/conciliacao");
}

onMounted(carregar);
</script>
