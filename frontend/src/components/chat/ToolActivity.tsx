"use client";

import { useState } from "react";
import { Box, CircularProgress, Collapse, IconButton, Paper, Typography } from "@mui/material";
import BuildIcon from "@mui/icons-material/Build";
import CheckCircleIcon from "@mui/icons-material/CheckCircle";
import ErrorIcon from "@mui/icons-material/Error";
import ExpandMoreIcon from "@mui/icons-material/ExpandMore";
import type { ToolPart } from "@/types";

const MAX_CHARS = 2000;

function truncate(text: string) {
  return text.length > MAX_CHARS ? `${text.slice(0, MAX_CHARS)}… (truncado, ${text.length} caracteres)` : text;
}

function pretty(text: string) {
  try {
    return JSON.stringify(JSON.parse(text), null, 2);
  } catch {
    return text;
  }
}

/** Cartão compacto de uma chamada de ferramenta: nome + estado, com argumentos/resultado expansíveis. */
export function ToolActivity({ part }: { part: ToolPart }) {
  const [open, setOpen] = useState(false);

  const statusIcon =
    part.status === "running" ? (
      <CircularProgress size={14} />
    ) : part.status === "error" ? (
      <ErrorIcon color="error" sx={{ fontSize: 16 }} />
    ) : (
      <CheckCircleIcon color="success" sx={{ fontSize: 16 }} />
    );

  return (
    <Paper variant="outlined" sx={{ px: 1.5, py: 0.75, borderRadius: 2, maxWidth: "75%" }}>
      <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
        <BuildIcon sx={{ fontSize: 14, color: "text.secondary" }} />
        <Typography variant="caption" sx={{ fontFamily: "monospace", flex: 1 }}>
          {part.name}
        </Typography>
        {statusIcon}
        <IconButton
          size="small"
          aria-label="Detalhes da ferramenta"
          onClick={() => setOpen((v) => !v)}
          sx={{ transform: open ? "rotate(180deg)" : "none" }}
        >
          <ExpandMoreIcon sx={{ fontSize: 16 }} />
        </IconButton>
      </Box>
      <Collapse in={open}>
        <Typography variant="caption" color="text.secondary">
          Argumentos
        </Typography>
        <Box component="pre" sx={{ m: 0, fontSize: 11, whiteSpace: "pre-wrap", wordBreak: "break-word" }}>
          {truncate(pretty(part.args || "{}"))}
        </Box>
        {part.result !== undefined && (
          <>
            <Typography variant="caption" color="text.secondary">
              Resultado
            </Typography>
            <Box component="pre" sx={{ m: 0, fontSize: 11, whiteSpace: "pre-wrap", wordBreak: "break-word" }}>
              {truncate(pretty(part.result))}
            </Box>
          </>
        )}
      </Collapse>
    </Paper>
  );
}
