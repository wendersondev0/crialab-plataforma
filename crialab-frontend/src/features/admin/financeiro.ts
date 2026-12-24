import { computed } from "vue";
import { useRoute } from "vue-router";
import type { AbaAdmin } from "./AdminQuadro.vue";

export interface Resumo {
  competencia: string; receita: number; gastosFixos: number; filamentos: number; outros: number; energia: number; investimento: number;
  despesaOperacional: number; resultadoOperacional: number; resultadoCaixa: number; lucro: number; quantidade: number; kwh: number;
}
export interface Lancamento { id: string; data: string | null; competencia: string; descricao: string; categoria: string; tipoInsumo: string; quantidade: number; valor: number; link: string; kwh: number | null; origem: string }
export interface Categoria { id: string; titulo: string }

const ABAS_DO_FINANCEIRO = { resumo: "Resumo", caderno: "Caderno", lancar: "Lançar", contas: "Contas" };
const PAGINAS = { "/admin/mes": "Mês", "/admin/energia": "Energia", "/admin/conciliacao": "Conciliação" };

export function useAbasFinanceiro() {
  const rota = useRoute();
  const aba = computed(() => {
    const pedida = String(rota.query.aba ?? "");
    return pedida in ABAS_DO_FINANCEIRO ? pedida : "resumo";
  });
  const abas = computed<AbaAdmin[]>(() => [
    ...Object.entries(ABAS_DO_FINANCEIRO).map(([id, nome]) => ({
      nome,
      para: { path: "/admin/financeiro", query: { ...(rota.path === "/admin/financeiro" ? rota.query : {}), aba: id } },
      ativa: rota.path === "/admin/financeiro" && aba.value === id,
    })),
    ...Object.entries(PAGINAS).map(([para, nome]) => ({ nome, para, ativa: rota.path === para })),
  ]);
  return { aba, abas };
}
