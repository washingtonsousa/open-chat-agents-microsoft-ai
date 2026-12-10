"use client";

import { Alert, Box } from "@mui/material";
import type { ToolPart } from "@/types";
import { ToolActivity } from "../ToolActivity";
import { parseGenerativeUi } from "./registry";

/** Troca o cartão de atividade pelo componente quando o resultado é UI válida; senão mantém o cartão. */
export function GenerativeUi({ part }: { part: ToolPart }) {
  const parsed = parseGenerativeUi(part.result);
  if (parsed.status === "ui") return <Box sx={{ width: "100%" }}>{parsed.element}</Box>;
  return (
    <Box sx={{ display: "flex", flexDirection: "column", gap: 0.5, alignItems: "flex-start" }}>
      <ToolActivity part={part} />
      {parsed.status === "invalid" && (
        <Alert severity="warning" sx={{ py: 0 }}>
          A interface gerada pelo modelo não pôde ser exibida ({parsed.reason}). Os dados estão no cartão acima.
        </Alert>
      )}
    </Box>
  );
}

/** Verdadeiro quando o resultado vira UI renderizável (usado para guardar a UI do turno). */
export function isRenderableUi(part: ToolPart): boolean {
  return parseGenerativeUi(part.result).status === "ui";
}
