import { ref } from "vue";
import { defineStore } from "pinia";
import { lerToken } from "./sessao";
import { requisitar } from "../../shared/http";

const CHAVE = "crialab-favoritos";

export { lerToken };

function ler(): string[] {
  try {
    const bruto = localStorage.getItem(CHAVE);
    if (!bruto) return [];
    const lista = JSON.parse(bruto) as unknown;
    return Array.isArray(lista) ? lista.filter((x): x is string => typeof x === "string") : [];
  } catch {
    return [];
  }
}

function salvar(lista: string[]) {
  localStorage.setItem(CHAVE, JSON.stringify(lista));
}

export const useFavoritos = defineStore("favoritos", () => {
  const ids = ref<string[]>(ler());

  function tem(produtoId: string) {
    return ids.value.some((x) => x.toLowerCase() === produtoId.toLowerCase());
  }

  function alternar(produtoId: string) {
    const lista = ler();
    const indice = lista.findIndex((x) => x.toLowerCase() === produtoId.toLowerCase());
    const agora = indice < 0;
    if (agora) lista.push(produtoId);
    else lista.splice(indice, 1);
    ids.value = lista;
    salvar(lista);
    return agora;
  }

  function limpar() {
    ids.value = [];
    localStorage.removeItem(CHAVE);
  }

  async function mesclarAnonimos() {
    const lista = ler();
    const token = lerToken();
    if (!lista.length || !token) return;
    const resposta = await requisitar("/api/conta/favoritos/mesclar", {
      method: "POST",
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json",
      },
      body: JSON.stringify({ ids: lista }),
    });
    if (!resposta.ok) return;
    limpar();
  }

  return { ids, tem, alternar, limpar, mesclarAnonimos };
});
