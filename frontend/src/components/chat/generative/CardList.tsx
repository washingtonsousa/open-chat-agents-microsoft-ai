"use client";

import { useState } from "react";
import { Box, Button, Card, CardActions, CardContent, CardMedia, Typography } from "@mui/material";
import OpenInNewIcon from "@mui/icons-material/OpenInNew";
import type { CardListData } from "./schemas";
import { safeHttpsUrl } from "./safe";

type Item = CardListData["items"][number];

function CardItem({ item }: { item: Item }) {
  const [imageFailed, setImageFailed] = useState(false);
  const image = safeHttpsUrl(item.image_url);
  const link = item.link ? safeHttpsUrl(item.link.url) : undefined;

  return (
    <Card variant="outlined" sx={{ display: "flex", flexDirection: "column", borderRadius: 2 }}>
      {image && !imageFailed && (
        <CardMedia
          component="img"
          image={image}
          alt=""
          loading="lazy"
          referrerPolicy="no-referrer"
          onError={() => setImageFailed(true)}
          sx={{ height: 120, objectFit: "cover" }}
        />
      )}
      <CardContent sx={{ flex: 1, pb: 1 }}>
        {/* texto do modelo sempre como nó de texto — nunca HTML */}
        <Typography variant="subtitle2" sx={{ fontWeight: 600 }}>
          {item.title}
        </Typography>
        {item.description && (
          <Typography variant="body2" color="text.secondary" sx={{ mt: 0.5 }}>
            {item.description}
          </Typography>
        )}
      </CardContent>
      {link && (
        <CardActions sx={{ pt: 0 }}>
          <Button size="small" href={link} target="_blank" rel="noopener noreferrer" endIcon={<OpenInNewIcon sx={{ fontSize: 14 }} />}>
            {item.link?.label || "Abrir"}
          </Button>
        </CardActions>
      )}
    </Card>
  );
}

export function CardList({ data }: { data: CardListData }) {
  return (
    <Box sx={{ width: "100%" }}>
      {data.title && (
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
          {data.title}
        </Typography>
      )}
      <Box sx={{ display: "grid", gap: 1.5, gridTemplateColumns: "repeat(auto-fill, minmax(210px, 1fr))" }}>
        {data.items.map((item, i) => (
          <CardItem key={i} item={item} />
        ))}
      </Box>
      {data.truncated && (
        <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5, display: "block" }}>
          Lista reduzida ao limite de 12 itens.
        </Typography>
      )}
    </Box>
  );
}
