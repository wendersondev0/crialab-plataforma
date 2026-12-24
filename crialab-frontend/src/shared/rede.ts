import { readonly, ref } from "vue";

const estado = ref(navigator.onLine);

window.addEventListener("online", () => (estado.value = true));
window.addEventListener("offline", () => (estado.value = false));

export const conectado = readonly(estado);

export async function buscarNaRede(url: string, opcoes?: RequestInit): Promise<Response> {
  try {
    const resposta = await fetch(url, opcoes);
    estado.value = true;
    return resposta;
  } catch (falha) {
    if (falha instanceof TypeError) estado.value = false;
    throw falha;
  }
}

export function registrarServiceWorker() {
  if (!import.meta.env.PROD || !("serviceWorker" in navigator)) return;
  window.addEventListener("load", () => {
    navigator.serviceWorker.register("/sw.js").catch((falha: unknown) => console.error("Falha ao registrar o service worker.", falha));
  });
}
