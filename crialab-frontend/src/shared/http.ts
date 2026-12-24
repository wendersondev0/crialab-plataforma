import { buscarNaRede } from "./rede";
import { atualizarToken, lerToken, limparToken } from "../features/loja/sessao";

const CABECALHO = "Authorization";
const PREFIXO = "Bearer ";

let renovacaoEmCurso: Promise<string | null> | null = null;

async function pedirNovoToken(): Promise<string | null> {
  const resposta = await buscarNaRede("/api/conta/renovar", { method: "POST", credentials: "include" });
  if (resposta.status === 401) {
    limparToken();
    return null;
  }
  if (!resposta.ok) return null;
  const corpo = (await resposta.json()) as { accessToken?: string };
  if (!corpo.accessToken) return null;
  atualizarToken(corpo.accessToken);
  return corpo.accessToken;
}

function renovarSessao(): Promise<string | null> {
  renovacaoEmCurso ??= pedirNovoToken().finally(() => {
    renovacaoEmCurso = null;
  });
  return renovacaoEmCurso;
}

export function cabecalhoSessao(): Record<string, string> {
  const token = lerToken();
  return token ? { [CABECALHO]: `${PREFIXO}${token}` } : {};
}

export async function requisitar(url: string, opcoes: RequestInit = {}): Promise<Response> {
  const resposta = await buscarNaRede(url, opcoes);
  const cabecalhos = new Headers(opcoes.headers);
  const enviado = cabecalhos.get(CABECALHO)?.slice(PREFIXO.length);
  if (resposta.status !== 401 || !enviado) return resposta;
  const atual = lerToken();
  const token = atual && atual !== enviado ? atual : await renovarSessao();
  if (!token) return resposta;
  cabecalhos.set(CABECALHO, `${PREFIXO}${token}`);
  return buscarNaRede(url, { ...opcoes, headers: cabecalhos });
}

export async function lerErros(resposta: Response): Promise<string[]> {
  const corpo = (await resposta.json().catch(() => null)) as { erros?: string[] } | null;
  return (corpo?.erros ?? []).filter((erro) => erro.trim());
}

export async function obterJson<T>(url: string): Promise<T> {
  const resposta = await buscarNaRede(url, { signal: AbortSignal.timeout(8000) });
  if (!resposta.ok) {
    throw new Error("Não foi possível carregar a loja.");
  }
  return (await resposta.json()) as T;
}
