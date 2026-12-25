export function moeda(valor: number): string {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

export function numero(valor: number, casas = 1): string {
  return valor.toLocaleString("pt-BR", { maximumFractionDigits: casas });
}

export function porcento(fracao: number): string {
  return `${numero(fracao * 100)}%`;
}

export function dataHora(iso: string | null): string {
  if (!iso) return "—";
  return new Date(iso).toLocaleString("pt-BR", { dateStyle: "short", timeStyle: "short" });
}

export function dataCurta(iso: string | null): string {
  if (!iso) return "—";
  return iso.slice(0, 10).split("-").reverse().join("/");
}

export function competenciaBr(competencia: string): string {
  if (competencia.length < 7) return competencia || "—";
  const data = new Date(`${competencia.slice(0, 7)}-15T12:00:00`);
  return data.toLocaleDateString("pt-BR", { month: "short", year: "numeric" });
}

export function paraCampoDataHora(data: Date): string {
  const local = new Date(data.getTime() - data.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 16);
}

export function hojeIso(): string {
  return paraCampoDataHora(new Date()).slice(0, 10);
}

const DIGITOS_DO_CEP = 8;
const DIGITOS_ANTES_DO_HIFEN = 5;

export function mascaraCep(valor: string): string {
  const digitos = valor.replace(/\D/g, "").slice(0, DIGITOS_DO_CEP);
  if (digitos.length <= DIGITOS_ANTES_DO_HIFEN) return digitos;
  return `${digitos.slice(0, DIGITOS_ANTES_DO_HIFEN)}-${digitos.slice(DIGITOS_ANTES_DO_HIFEN)}`;
}

export function cepCompleto(valor: string): boolean {
  return valor.replace(/\D/g, "").length === DIGITOS_DO_CEP;
}

export function diasUteis(dias: number): string {
  return dias === 1 ? "1 dia útil" : `${dias} dias úteis`;
}
