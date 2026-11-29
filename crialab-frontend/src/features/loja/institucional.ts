export interface IdentidadeInstitucional {
  nome: string;
  cnpj: string;
  email: string;
  telefone: string;
  whatsapp: string;
  instagram: string;
  tiktok: string;
  youtube: string;
  shopee: string;
  mercadoLivre: string;
  endereco: string;
  horario: string;
}

export interface ParceiroInstitucional {
  id: string;
  nome: string;
  logo: string;
  url: string;
}

export interface Institucional {
  identidade: IdentidadeInstitucional;
  parceiros: ParceiroInstitucional[];
}

export const telefoneLoja = "tel:+5527996530954";

export function preenchido(valor: string | null | undefined): boolean {
  return !!valor && valor.trim().length > 0;
}

export function whatsappSobre(url: string): string {
  if (!preenchido(url)) return "#";
  const texto = "Olá! Quero saber mais sobre impressão 3D e peças personalizadas na Cria Lab.";
  return `${url}?text=${encodeURIComponent(texto)}`;
}
