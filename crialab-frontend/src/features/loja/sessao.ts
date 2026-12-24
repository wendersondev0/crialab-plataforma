const CHAVE_TOKEN = "crialab-access-token";

export function lerToken(): string | null {
  const local = localStorage.getItem(CHAVE_TOKEN);
  if (local && local.trim()) return local;
  const sessao = sessionStorage.getItem(CHAVE_TOKEN);
  return sessao && sessao.trim() ? sessao : null;
}

export function gravarToken(token: string, lembrar: boolean) {
  limparToken();
  const destino = lembrar ? localStorage : sessionStorage;
  destino.setItem(CHAVE_TOKEN, token);
}

export function atualizarToken(token: string) {
  gravarToken(token, localStorage.getItem(CHAVE_TOKEN) !== null);
}

export function limparToken() {
  localStorage.removeItem(CHAVE_TOKEN);
  sessionStorage.removeItem(CHAVE_TOKEN);
}

export function destinoLocal(valor: unknown, padrao: string) {
  if (typeof valor !== "string") return padrao;
  const texto = valor.trim();
  if (!texto.startsWith("/") || texto.startsWith("//") || texto.includes("\\") || texto.includes("://")) return padrao;
  return texto;
}
