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
