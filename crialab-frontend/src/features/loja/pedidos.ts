export const ETAPAS_DO_PEDIDO = ["Pedido feito", "Pago", "Em produção", "Enviado", "Entregue"];

const POSICAO: Record<string, number> = {
  novo: 0,
  "aguardando pagamento": 0,
  pago: 1,
  "em produção": 2,
  enviado: 3,
  entregue: 4,
};

const FORMAS: Record<string, string> = { pix: "Pix", boleto: "Boleto", cartao: "Cartão" };

export type Tom = "espera" | "bom" | "fim";

export function posicaoDoPedido(status: string): number | null {
  return POSICAO[status] ?? null;
}

export function tomDoStatus(status: string): Tom {
  if (["cancelado", "devolvido", "recusado"].includes(status)) return "fim";
  if (["novo", "aguardando pagamento", "aguardando"].includes(status)) return "espera";
  return "bom";
}

export function formaPagamento(forma: string): string {
  return FORMAS[forma] ?? forma;
}
