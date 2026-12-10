/** Só URLs https absolutas passam; qualquer outra coisa (javascript:, http:, data:, relativa) vira undefined. */
export function safeHttpsUrl(raw: string | null | undefined): string | undefined {
  if (!raw) return undefined;
  try {
    const url = new URL(raw);
    return url.protocol === "https:" ? url.href : undefined;
  } catch {
    return undefined;
  }
}

// mesma regra da rota /api/v1/lab-assets do backend: segmentos [a-z0-9_-] com "/" simples e extensão de imagem
const LAB_KEY = /^(?:[a-z0-9][a-z0-9_-]*\/)*[a-z0-9][a-z0-9_-]*\.(?:jpg|jpeg|png|webp)$/;

/** Monta a URL da imagem do laboratório a partir da chave do ativo; qualquer outra coisa (URL externa, `..`) vira undefined. */
export function labImageUrl(key: string | null | undefined, baseUrl: string): string | undefined {
  if (!key || key.length > 200 || !LAB_KEY.test(key)) return undefined;
  return `${baseUrl.replace(/\/$/, "")}/api/v1/lab-assets/${key}`;
}

const brl = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL" });
const brlInt = new Intl.NumberFormat("pt-BR", { style: "currency", currency: "BRL", maximumFractionDigits: 0 });

/** Formata reais (preço numérico vindo do mock); inteiros sem centavos. */
export function formatBrl(value: number): string {
  return Number.isInteger(value) ? brlInt.format(value) : brl.format(value);
}

export function formatKm(value: number): string {
  return `${new Intl.NumberFormat("pt-BR").format(value)} km`;
}
