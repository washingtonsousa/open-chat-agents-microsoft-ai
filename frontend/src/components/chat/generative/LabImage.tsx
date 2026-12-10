"use client";

import { useState } from "react";
import { CardMedia } from "@mui/material";
import { BASE_URL } from "@/services/api";
import { labImageUrl } from "./safe";

/** Imagem de ativo do laboratório (por chave, nunca por URL); some sem deixar lacuna se a chave é inválida ou a imagem falha. */
export function LabImage({ imageKey, height = 140 }: { imageKey: string | null | undefined; height?: number }) {
  const [failed, setFailed] = useState(false);
  const src = labImageUrl(imageKey, BASE_URL);
  if (!src || failed) return null;
  return (
    <CardMedia
      component="img"
      image={src}
      alt=""
      loading="lazy"
      referrerPolicy="no-referrer"
      onError={() => setFailed(true)}
      sx={{ height, objectFit: "cover" }}
    />
  );
}
