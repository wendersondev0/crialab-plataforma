<template>
  <p v-if="!lancamentos.length" class="adm-vazio">Nenhum lançamento neste filtro.</p>
  <section v-for="grupo in grupos" :key="grupo.id">
    <h2>{{ grupo.titulo }} · {{ moeda(grupo.total) }}</h2>
    <div class="adm-tabela">
      <table>
        <thead><tr><th>Data</th><th>Descrição</th><th>Tipo</th><th class="valor">Qtd</th><th class="valor">Valor</th><th><span class="so-leitor">Ações</span></th></tr></thead>
        <tbody>
          <tr v-for="item in grupo.itens" :key="item.id">
            <td>{{ dataCurta(item.data) }}</td>
            <td><a v-if="item.link" :href="item.link" target="_blank" rel="noopener noreferrer">{{ item.descricao }}</a><template v-else>{{ item.descricao }}</template></td>
            <td>{{ item.tipoInsumo || "—" }}</td>
            <td class="valor">{{ numero(item.quantidade, 2) }}</td>
            <td class="valor">{{ moeda(item.valor) }}</td>
            <td><button class="adm-linha perigo" :disabled="ocupado" :aria-label="`Estornar ${item.descricao}`" @click="estornar(item)">Estornar</button></td>
          </tr>
        </tbody>
      </table>
    </div>
  </section>
</template>

<script setup lang="ts">
import { computed } from "vue";
import { dataCurta, moeda, numero } from "../../shared/formato";
import type { Categoria, Lancamento } from "./financeiro";

const props = defineProps<{ lancamentos: Lancamento[]; categorias: Categoria[]; ocupado: boolean }>();
const emit = defineEmits<{ estornar: [id: string] }>();
const grupos = computed(() =>
  props.categorias
    .map((categoria) => {
      const itens = props.lancamentos.filter((item) => item.categoria === categoria.id);
      return { ...categoria, itens, total: itens.reduce((soma, item) => soma + item.valor, 0) };
    })
    .filter((grupo) => grupo.itens.length),
);

function estornar(item: Lancamento) {
  if (window.confirm(`Estornar "${item.descricao}"? Ele sai dos resumos.`)) emit("estornar", item.id);
}
</script>
