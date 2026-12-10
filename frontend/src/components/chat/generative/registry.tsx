import type { ReactElement } from "react";
import type { ZodType } from "zod";
import { cardListSchema, financingSchema, productListSchema, tableSchema, vehicleListSchema } from "./schemas";
import { CardList } from "./CardList";
import { DataTable } from "./DataTable";
import { VehicleCards } from "./VehicleCards";
import { ProductCards } from "./ProductCards";
import { FinancingSummary } from "./FinancingSummary";

interface Entry {
  schema: ZodType;
  render: (data: never) => ReactElement;
}

/**
 * Registry fechado: o `type` do resultado de uma tool escolhe o componente. Para adicionar um tipo novo:
 * schema em schemas.ts + componente + entrada aqui + tool correspondente no GenerativeUiToolProvider.
 */
export const registry: Record<string, Entry> = {
  card_list: { schema: cardListSchema, render: (data) => <CardList data={data} /> },
  table: { schema: tableSchema, render: (data) => <DataTable data={data} /> },
  // tipos de domínio: o mock devolve dados; o front decide o visual (imagem por chave de ativo, preço formatado aqui)
  vehicle_list: { schema: vehicleListSchema, render: (data) => <VehicleCards data={data} /> },
  product_list: { schema: productListSchema, render: (data) => <ProductCards data={data} /> },
  financing_simulation: { schema: financingSchema, render: (data) => <FinancingSummary data={data} /> },
};

export type GenerativeParse =
  | { status: "ui"; element: ReactElement }
  | { status: "invalid"; reason: string }
  | { status: "none" };

function parseJson(content: string): unknown {
  const first = JSON.parse(content);
  // o resultado pode chegar como texto JSON dentro de uma string JSON
  return typeof first === "string" ? JSON.parse(first) : first;
}

function hasType(value: unknown): boolean {
  return typeof (value as { type?: unknown } | null)?.type === "string";
}

function textOf(value: unknown): string | undefined {
  const text = (value as { text?: unknown } | null)?.text;
  return typeof text === "string" ? text : undefined;
}

function tryParse(text: string): unknown {
  try {
    return parseJson(text);
  } catch {
    return undefined;
  }
}

/**
 * Abre o envelope de tools MCP externas. Observado: o conteúdo chega como o JSON de um `TextContent` ({"text": "<JSON do mock>"});
 * também aceitamos lista de TextContent e o formato `CallToolResult` (`structuredContent` com `type`, ou o primeiro `content[].text`).
 * Resultados que já têm `type` (tools nativas) passam direto, sem alteração.
 */
function unwrapMcp(json: unknown): unknown {
  if (hasType(json) || json === null || typeof json !== "object") return json;
  if (Array.isArray(json)) {
    const text = json.map(textOf).find((t) => t !== undefined);
    return text !== undefined ? tryParse(text) : json;
  }
  const direct = textOf(json);
  if (direct !== undefined) return tryParse(direct);
  const envelope = json as { structuredContent?: unknown; content?: unknown };
  if (hasType(envelope.structuredContent)) return envelope.structuredContent;
  if (Array.isArray(envelope.content)) {
    const text = envelope.content.map(textOf).find((t) => t !== undefined);
    if (text !== undefined) return tryParse(text);
  }
  return json;
}

/** none = não é UI gerada (cartão comum); invalid = tipo registrado mas JSON não passou no schema. */
export function parseGenerativeUi(content: string | undefined): GenerativeParse {
  if (!content) return { status: "none" };
  let json: unknown;
  try {
    json = unwrapMcp(parseJson(content));
  } catch {
    return { status: "none" };
  }
  const type = (json as { type?: unknown } | null)?.type;
  if (typeof type !== "string" || !Object.prototype.hasOwnProperty.call(registry, type)) return { status: "none" };

  const entry = registry[type];
  const parsed = entry.schema.safeParse(json);
  if (!parsed.success) {
    const first = parsed.error.issues[0];
    const reason = `${first.path.join(".") || "(raiz)"}: ${first.message}`;
    return { status: "invalid", reason };
  }
  return { status: "ui", element: entry.render(parsed.data as never) };
}
