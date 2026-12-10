"use client";

import { Box, Button, Card, CardActions, CardContent, Chip, Rating, Typography } from "@mui/material";
import ShoppingCartOutlinedIcon from "@mui/icons-material/ShoppingCartOutlined";
import type { ProductListData } from "./schemas";
import { formatBrl } from "./safe";
import { LabImage } from "./LabImage";

type Item = ProductListData["items"][number];

function ProductCard({ item }: { item: Item }) {
  const unavailable = item.in_stock === false || item.stock === 0;
  const attributes = item.attributes ?? [];
  const extra = Math.max(0, (item.attributes_count ?? attributes.length) - attributes.length);
  const hasDiscount = item.old_price != null && item.old_price > item.price;

  return (
    <Card variant="outlined" sx={{ display: "flex", flexDirection: "column", borderRadius: 2, opacity: unavailable ? 0.75 : 1 }}>
      <LabImage imageKey={item.image} />
      <CardContent sx={{ flex: 1, pb: 1 }}>
        <Typography variant="subtitle2" sx={{ fontWeight: 600 }}>
          {item.name}
        </Typography>
        {(item.brand || item.category) && (
          <Typography variant="caption" color="text.secondary" sx={{ display: "block" }}>
            {[item.brand, item.category].filter(Boolean).join(" · ")}
          </Typography>
        )}
        {item.rating != null && (
          <Box sx={{ display: "flex", alignItems: "center", gap: 0.5, mt: 0.25 }}>
            <Rating value={item.rating} precision={0.1} size="small" readOnly />
            <Typography variant="caption" color="text.secondary">
              {item.rating.toFixed(1)}
              {item.review_count != null ? ` (${item.review_count})` : ""}
            </Typography>
          </Box>
        )}
        <Box sx={{ display: "flex", alignItems: "baseline", gap: 1, mt: 0.75 }}>
          <Typography variant="h6" sx={{ fontWeight: 700 }}>
            {formatBrl(item.price)}
          </Typography>
          {hasDiscount && (
            <Typography variant="body2" color="text.secondary" sx={{ textDecoration: "line-through" }}>
              {formatBrl(item.old_price as number)}
            </Typography>
          )}
        </Box>
        {unavailable && <Chip size="small" color="warning" label="Indisponível" sx={{ mt: 0.5 }} />}
        {attributes.length > 0 && (
          <Box sx={{ display: "flex", flexWrap: "wrap", gap: 0.5, mt: 1 }}>
            {attributes.map((a, i) => (
              <Chip key={i} size="small" variant="outlined" label={`${a.label}: ${a.value}`} />
            ))}
            {extra > 0 && <Chip size="small" label={`+${extra}`} />}
          </Box>
        )}
      </CardContent>
      <CardActions sx={{ pt: 0 }}>
        {/* sem ação por enquanto (laboratório de demonstração) */}
        <Button size="small" variant="contained" disabled={unavailable} startIcon={<ShoppingCartOutlinedIcon />} onClick={() => undefined}>
          Comprar
        </Button>
      </CardActions>
    </Card>
  );
}

export function ProductCards({ data }: { data: ProductListData }) {
  return (
    <Box sx={{ width: "100%" }}>
      {data.title && (
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
          {data.title}
        </Typography>
      )}
      <Box sx={{ display: "grid", gap: 1.5, gridTemplateColumns: "repeat(auto-fill, minmax(230px, 1fr))" }}>
        {data.items.map((item, i) => (
          <ProductCard key={item.id ?? i} item={item} />
        ))}
      </Box>
    </Box>
  );
}
