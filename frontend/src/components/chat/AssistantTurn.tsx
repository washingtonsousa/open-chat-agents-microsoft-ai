"use client";

import { Avatar, Box, Paper, Typography } from "@mui/material";
import SmartToyIcon from "@mui/icons-material/SmartToy";
import type { TurnPart } from "@/types";
import { AssistantMarkdown } from "./AssistantMarkdown";
import { GenerativeUi } from "./generative/GenerativeUi";

interface Props {
  parts: TurnPart[];
  /** Mostra "Pensando…" ao final (turno ao vivo, antes de chegar texto novo). */
  pending?: boolean;
}

/**
 * Uma resposta do assistente: um avatar e uma única coluna (mesma borda e largura) onde texto, cards, tabelas
 * e atividade de tools aparecem na ordem em que chegaram, com um espaçamento único. Serve ao turno ao vivo e
 * ao já terminado, para que o fim do streaming não mude o layout.
 */
export function AssistantTurn({ parts, pending = false }: Props) {
  return (
    <Box sx={{ display: "flex", gap: 1, alignItems: "flex-start" }}>
      <Avatar sx={{ width: 28, height: 28, bgcolor: "primary.main", mt: 0.25 }}>
        <SmartToyIcon sx={{ fontSize: 16 }} />
      </Avatar>
      <Box sx={{ flex: 1, minWidth: 0, maxWidth: 760, display: "flex", flexDirection: "column", gap: 1, alignItems: "flex-start" }}>
        {parts.map((p) => {
          if (p.kind === "tool") return <GenerativeUi key={p.id} part={p} />;
          if (!p.text.trim()) return null;
          return (
            <Paper
              key={p.id}
              elevation={2}
              sx={{ maxWidth: "100%", px: 2, py: 1.25, borderRadius: 3, borderBottomLeftRadius: 4, bgcolor: "background.paper" }}
            >
              <AssistantMarkdown text={p.text} />
            </Paper>
          );
        })}
        {pending && (
          <Typography variant="caption" color="text.secondary">
            Pensando…
          </Typography>
        )}
      </Box>
    </Box>
  );
}
