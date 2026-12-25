import { ref } from "vue";
import { defineStore } from "pinia";

export interface ItemCarrinho {
  produtoId: string;
  titulo: string;
  precoUnitario: number;
  quantidade: number;
  cor: string | null;
  tamanho: string | null;
  detalhes: string | null;
  foto?: string | null;
}

const CHAVE = "crialab-carrinho";

function ler(): ItemCarrinho[] {
  try {
    const bruto = localStorage.getItem(CHAVE);
    if (!bruto) return [];
    const lista = JSON.parse(bruto) as unknown;
    return Array.isArray(lista) ? (lista as ItemCarrinho[]) : [];
  } catch {
    return [];
  }
}

export const useCarrinho = defineStore("carrinho", () => {
  const itens = ref<ItemCarrinho[]>(ler());

  function salvar() {
    localStorage.setItem(CHAVE, JSON.stringify(itens.value));
  }

  function adicionar(item: ItemCarrinho) {
    const limpo: ItemCarrinho = {
      produtoId: item.produtoId,
      titulo: item.titulo,
      precoUnitario: item.precoUnitario,
      quantidade: item.quantidade,
      cor: item.cor,
      tamanho: item.tamanho,
      detalhes: item.detalhes,
      foto: item.foto ?? null,
    };
    const existente = itens.value.find(
      (x) => x.produtoId === limpo.produtoId && x.cor === limpo.cor && x.tamanho === limpo.tamanho && x.detalhes === limpo.detalhes,
    );
    if (existente) existente.quantidade += limpo.quantidade;
    else itens.value.push(limpo);
    salvar();
  }

  function mudarQuantidade(indice: number, quantidade: number) {
    const item = itens.value[indice];
    if (!item) return;
    item.quantidade = Math.max(1, quantidade);
    salvar();
  }

  function remover(indice: number) {
    itens.value.splice(indice, 1);
    salvar();
  }

  function subtotal() {
    return itens.value.reduce((soma, item) => soma + item.precoUnitario * item.quantidade, 0);
  }

  function limpar() {
    itens.value = [];
    salvar();
  }

  return { itens, adicionar, mudarQuantidade, remover, subtotal, limpar };
});
