import { reactive } from "vue";
import { useRoute, useRouter } from "vue-router";
import { cabecalhoSessao, lerErros, requisitar } from "../../shared/http";

const FALHA_LEITURA = "Não foi possível carregar os dados.";
const FALHA_GRAVACAO = "Não foi possível salvar. Tente de novo.";

export interface EstadoAdmin {
  carregando: boolean;
  pronto: boolean;
  semAcesso: boolean;
  agindo: boolean;
  ok: string;
  erros: string[];
}

export function useAdmin() {
  const rota = useRoute();
  const router = useRouter();
  const estado = reactive<EstadoAdmin>({
    carregando: false,
    pronto: false,
    semAcesso: false,
    agindo: false,
    ok: "",
    erros: [],
  });

  async function pedir(url: string, opcoes: RequestInit = {}): Promise<Response | null> {
    const resposta = await requisitar(url, {
      ...opcoes,
      headers: { ...cabecalhoSessao(), ...(opcoes.headers as Record<string, string> | undefined) },
    });
    if (resposta.status === 401) {
      await router.replace({ path: "/conta/entrar", query: { returnUrl: rota.fullPath } });
      return null;
    }
    if (resposta.status === 403) {
      estado.semAcesso = true;
      return null;
    }
    return resposta;
  }

  async function ler<T>(url: string): Promise<T | null> {
    estado.carregando = true;
    try {
      const resposta = await pedir(url);
      if (!resposta) return null;
      if (!resposta.ok) throw new Error(FALHA_LEITURA);
      estado.pronto = true;
      return (await resposta.json()) as T;
    } catch {
      estado.erros = [FALHA_LEITURA];
      return null;
    } finally {
      estado.carregando = false;
    }
  }

  async function executar(acao: () => Promise<Response | null>, mensagem: string): Promise<Response | null> {
    if (estado.agindo) return null;
    estado.ok = "";
    estado.erros = [];
    estado.agindo = true;
    try {
      const resposta = await acao();
      if (!resposta) return null;
      if (!resposta.ok) {
        const erros = await lerErros(resposta);
        estado.erros = erros.length ? erros : [FALHA_GRAVACAO];
        return null;
      }
      estado.ok = mensagem;
      return resposta;
    } catch {
      estado.erros = [FALHA_GRAVACAO];
      return null;
    } finally {
      estado.agindo = false;
    }
  }

  async function enviar(metodo: "POST" | "PUT" | "DELETE", url: string, corpo?: unknown, mensagem = ""): Promise<boolean> {
    const opcoes: RequestInit = { method: metodo };
    if (corpo !== undefined) {
      opcoes.headers = { "Content-Type": "application/json" };
      opcoes.body = JSON.stringify(corpo);
    }
    return (await executar(() => pedir(url, opcoes), mensagem)) !== null;
  }

  async function enviarArquivo(url: string, arquivo: File, campos: Record<string, string> = {}): Promise<string | null> {
    const corpo = new FormData();
    corpo.append("arquivo", arquivo);
    Object.entries(campos).forEach(([nome, valor]) => corpo.append(nome, valor));
    const resposta = await executar(() => pedir(url, { method: "POST", body: corpo }), "");
    return resposta ? ((await resposta.json()) as { arquivo: string }).arquivo : null;
  }

  async function baixar(url: string, nome: string): Promise<void> {
    const resposta = await executar(() => pedir(url), "");
    if (!resposta) return;
    const endereco = URL.createObjectURL(await resposta.blob());
    const link = document.createElement("a");
    link.href = endereco;
    link.download = nome;
    link.click();
    URL.revokeObjectURL(endereco);
  }

  return { estado, ler, enviar, enviarArquivo, baixar };
}
