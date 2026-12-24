<template>
  <AdminQuadro titulo="Patrimônio" intro="Máquinas, filamentos, embalagens e insumos da oficina." :estado="estado" :abas="abas" @recarregar="carregar">
    <template v-if="dados">
      <p v-if="dados.contagens.alertas" class="adm-aviso">{{ dados.contagens.alertas }} {{ dados.contagens.alertas === 1 ? "item está" : "itens estão" }} no mínimo ou abaixo dele.</p>
      <form v-if="aba !== 'compras'" class="adm-form" @submit.prevent="carregar">
        <label>Buscar<input v-model="busca" type="search" placeholder="Nome, marca, cor ou local" /></label>
        <button class="adm-linha">Filtrar</button>
      </form>

      <section v-if="dados.maquinas.length">
        <h2>Máquinas e equipamentos</h2>
        <div class="adm-grade">
          <article v-for="maquina in dados.maquinas" :key="maquina.id" class="adm-cartao">
            <div class="adm-topo">
              <strong>{{ maquina.nome }}</strong>
              <span class="adm-selo" :data-tom="maquina.status === 'ativa' ? undefined : 'alerta'">{{ STATUS[maquina.status] ?? maquina.status }}</span>
            </div>
            <p class="adm-discreto">{{ [maquina.categoria, maquina.marca, maquina.modelo, maquina.local].filter(Boolean).join(" · ") }}</p>
            <label>Status
              <select :value="maquina.status" :disabled="estado.agindo" @change="mudarStatus(maquina.id, $event)">
                <option v-for="(nome, id) in STATUS" :key="id" :value="id">{{ nome }}</option>
              </select>
            </label>
            <details>
              <summary>Detalhes</summary>
              <p v-if="maquina.serial">Série {{ maquina.serial }}</p>
              <p>Consumo {{ numero(maquina.watts) }} W</p>
              <p>Compra {{ maquina.adquiridoEm ? dataCurta(maquina.adquiridoEm) : competenciaBr(maquina.compraCompetencia) }} · {{ moeda(maquina.compraValor) }}</p>
              <p v-if="maquina.notas">{{ maquina.notas }}</p>
            </details>
          </article>
        </div>
      </section>

      <section v-if="dados.insumos.length">
        <h2>Filamentos e insumos</h2>
        <div class="adm-grade">
          <article v-for="insumo in dados.insumos" :key="insumo.id" class="adm-cartao">
            <div class="adm-topo">
              <strong>{{ insumo.nome }}</strong>
              <span v-if="insumo.alerta" class="adm-selo" data-tom="alerta">repor</span>
            </div>
            <p class="adm-discreto">{{ [insumo.categoria, insumo.fornecedor].filter(Boolean).join(" · ") }}</p>
            <p>Saldo {{ numero(insumo.saldo, 2) }} {{ insumo.unidade }} · mínimo {{ numero(insumo.minimo, 2) }}</p>
            <div v-for="linha in linhas(insumo)" :key="linha.caminho" class="adm-saldo">
              <span><i v-if="linha.hex" class="adm-cor" :style="{ background: linha.hex }"></i>{{ linha.nome }}</span>
              <span class="adm-acoes">
                <button class="adm-linha" :disabled="estado.agindo || linha.saldo <= 0" :aria-label="`Diminuir ${linha.nome}`" @click="ajustar(linha, -1)">−</button>
                <strong>{{ numero(linha.saldo, 2) }}</strong>
                <button class="adm-linha" :disabled="estado.agindo" :aria-label="`Aumentar ${linha.nome}`" @click="ajustar(linha, 1)">+</button>
              </span>
            </div>
          </article>
        </div>
      </section>

      <p v-if="aba !== 'compras' && !dados.maquinas.length && !dados.insumos.length" class="adm-vazio">Nada encontrado aqui.</p>

      <section v-if="dados.referencias.length">
        <h2>Referência de custo de compra</h2>
        <div class="adm-tabela">
          <table>
            <thead><tr><th>Grupo</th><th>Item</th><th class="valor">Média</th><th class="valor">Mediana</th><th class="valor">Quantidade</th><th class="valor">Compras</th></tr></thead>
            <tbody>
              <tr v-for="item in dados.referencias" :key="item.grupo + item.nome">
                <td>{{ item.grupo }}</td><td>{{ item.nome }}</td>
                <td class="valor">{{ moeda(item.media) }}/{{ item.unidade }}</td><td class="valor">{{ moeda(item.mediana) }}</td>
                <td class="valor">{{ numero(item.quantidade, 2) }} {{ item.unidade }}</td><td class="valor">{{ item.compras }}</td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section v-if="aba === 'compras'">
        <p v-if="!dados.compras.length" class="adm-vazio">Nenhuma compra de patrimônio registrada.</p>
        <div v-else class="adm-tabela">
          <table>
            <thead><tr><th>Compra</th><th>Mês</th><th class="valor">Valor</th></tr></thead>
            <tbody>
              <tr v-for="(compra, indice) in dados.compras" :key="indice"><td>{{ compra.descricao }}</td><td>{{ competenciaBr(compra.competencia) }}</td><td class="valor">{{ moeda(compra.valor) }}</td></tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </AdminQuadro>
</template>

<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { useRoute } from "vue-router";
import { competenciaBr, dataCurta, moeda, numero } from "../../shared/formato";
import AdminQuadro from "./AdminQuadro.vue";
import { useAdmin } from "./useAdmin";

interface Maquina { id: string; nome: string; categoria: string; marca: string; modelo: string; serial: string; local: string; status: string; notas: string; watts: number; adquiridoEm: string | null; compraCompetencia: string; compraValor: number }
interface Parte { id: string; nome: string; hex: string; saldo: number; unidade: string }
interface Insumo { id: string; nome: string; categoria: string; unidade: string; fornecedor: string; saldo: number; minimo: number; alerta: boolean; cores: Parte[]; variantes: Parte[] }
interface Referencia { grupo: string; nome: string; unidade: string; media: number; mediana: number; quantidade: number; compras: number }
interface Patrimonio {
  contagens: { tudo: number; impressoras: number; filamentos: number; embalagens: number; insumos: number; equipamentos: number; alertas: number };
  maquinas: Maquina[];
  insumos: Insumo[];
  compras: { descricao: string; competencia: string; valor: number }[];
  referencias: Referencia[];
}
interface Linha { caminho: string; nome: string; hex: string; saldo: number; passo: number }

const BASE = "/api/admin/patrimonio";
const PASSO_FRACIONADO = 0.1;
const STATUS: Record<string, string> = { ativa: "Ativa", manutencao: "Em manutenção", parada: "Parada", baixada: "Baixada" };
const ABAS = ["tudo", "impressoras", "filamentos", "embalagens", "insumos", "equipamentos"] as const;
const rota = useRoute();
const { estado, ler, enviar } = useAdmin();
const busca = ref("");
const dados = ref<Patrimonio | null>(null);
const aba = computed(() => [...ABAS, "compras"].find((item) => item === rota.query.aba) ?? "tudo");
const abas = computed(() => [
  ...ABAS.map((id) => ({
    nome: `${id[0].toUpperCase()}${id.slice(1)}${dados.value ? ` (${dados.value.contagens[id]})` : ""}`,
    para: { path: "/admin/patrimonio", query: { aba: id } },
    ativa: aba.value === id,
  })),
  { nome: "Compras", para: { path: "/admin/patrimonio", query: { aba: "compras" } }, ativa: aba.value === "compras" },
]);

function linhas(insumo: Insumo): Linha[] {
  const base = `${BASE}/insumos/${insumo.id}`;
  if (insumo.cores.length) return insumo.cores.map((cor) => ({ ...cor, caminho: `${base}/cores/${cor.id}/ajuste`, passo: PASSO_FRACIONADO }));
  if (insumo.variantes.length) return insumo.variantes.map((item) => ({ ...item, caminho: `${base}/variantes/${item.id}/ajuste`, passo: 1 }));
  const passo = insumo.categoria === "Filamento" ? PASSO_FRACIONADO : 1;
  return [{ caminho: `${base}/ajuste`, nome: "Ajustar saldo", hex: "", saldo: insumo.saldo, passo }];
}

async function carregar() {
  dados.value = (await ler<Patrimonio>(`${BASE}?${new URLSearchParams({ aba: aba.value, q: busca.value })}`)) ?? dados.value;
}

async function mudarStatus(id: string, evento: Event) {
  await enviar("POST", `${BASE}/maquinas/${id}/status`, { status: (evento.target as HTMLSelectElement).value }, "Status da máquina atualizado.");
  await carregar();
}

async function ajustar(linha: Linha, sentido: number) {
  if (await enviar("POST", linha.caminho, { delta: linha.passo * sentido })) await carregar();
}

onMounted(carregar);
watch(aba, carregar);
</script>
