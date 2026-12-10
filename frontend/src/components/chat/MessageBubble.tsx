"use client";

import { useEffect, useState } from "react";
import { Avatar, Box, Chip, Paper, Typography } from "@mui/material";
import AutoFixHighIcon from "@mui/icons-material/AutoFixHigh";
import PersonIcon from "@mui/icons-material/Person";
import { authHeaders, BASE_URL } from "@/services/api";
import type { Message } from "@/types";
import { AssistantTurn } from "./AssistantTurn";

interface Props {
  message: Message;
}

/**
 * A imagem de uma mensagem é servida atrás de autenticação, então não dá pra usar
 * <img src> puro (não manda header de Authorization) — busca via fetch e vira blob URL.
 */
function AuthenticatedImage({ path }: { path: string }) {
  const [blobUrl, setBlobUrl] = useState<string | null>(null);

  useEffect(() => {
    let objectUrl: string | null = null;
    let cancelled = false;

    fetch(`${BASE_URL}/api/v1${path}`, { headers: authHeaders() })
      .then((res) => (res.ok ? res.blob() : Promise.reject(new Error("Falha ao carregar imagem"))))
      .then((blob) => {
        if (cancelled) return;
        objectUrl = URL.createObjectURL(blob);
        setBlobUrl(objectUrl);
      })
      .catch(() => {});

    return () => {
      cancelled = true;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [path]);

  if (!blobUrl) return null;

  return (
    <Box
      component="img"
      src={blobUrl}
      alt="Imagem anexada"
      sx={{ maxWidth: "100%", maxHeight: 280, borderRadius: 2, display: "block", mb: 1 }}
    />
  );
}

export function MessageBubble({ message }: Props) {
  const isUser = message.role === "user";

  // resposta do assistente: mesmo componente do turno ao vivo, para o layout não mudar quando a mensagem é persistida
  if (!isUser) return <AssistantTurn parts={[{ kind: "text", id: message.id, text: message.content }]} />;

  return (
    <Box sx={{ display: "flex", justifyContent: "flex-end", gap: 1, alignItems: "flex-end" }}>
      <Paper
        elevation={2}
        sx={{
          maxWidth: "75%",
          px: 2,
          py: 1.25,
          borderRadius: 3,
          bgcolor: "primary.main",
          color: "primary.contrastText",
          borderBottomRightRadius: 4,
        }}
      >
        {message.image_url && <AuthenticatedImage path={message.image_url} />}
        {(message.skills ?? []).length > 0 && (
          <Box sx={{ display: "flex", flexWrap: "wrap", gap: 0.5, mb: 0.75 }}>
            {message.skills.map((name) => (
              <Chip
                key={name}
                size="small"
                icon={<AutoFixHighIcon />}
                label={`skill: ${name}`}
                sx={{ bgcolor: "rgba(255,255,255,0.2)", color: "inherit", "& .MuiChip-icon": { color: "inherit" } }}
              />
            ))}
          </Box>
        )}
        <Typography variant="body2" sx={{ whiteSpace: "pre-wrap" }}>
          {message.content}
        </Typography>
      </Paper>
      <Avatar sx={{ width: 28, height: 28, bgcolor: "grey.400" }}>
        <PersonIcon sx={{ fontSize: 16 }} />
      </Avatar>
    </Box>
  );
}
