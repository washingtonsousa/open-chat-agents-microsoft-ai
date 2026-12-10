"use client";

import { Box, Button, Card, CardActions, CardContent, Chip, Typography } from "@mui/material";
import ShoppingCartOutlinedIcon from "@mui/icons-material/ShoppingCartOutlined";
import type { VehicleListData } from "./schemas";
import { formatBrl, formatKm } from "./safe";
import { LabImage } from "./LabImage";

type Item = VehicleListData["items"][number];

function VehicleCard({ item }: { item: Item }) {
  const name = [item.brand, item.model, item.trim].filter(Boolean).join(" ");
  const facts = [item.year, item.mileage != null ? formatKm(item.mileage) : null, item.fuel, item.transmission, item.body, item.color].filter(
    (v) => v !== null && v !== undefined && v !== ""
  );
  const options = item.options ?? [];
  const extra = Math.max(0, (item.options_count ?? options.length) - options.length);

  return (
    <Card variant="outlined" sx={{ display: "flex", flexDirection: "column", borderRadius: 2 }}>
      <LabImage imageKey={item.image} />
      <CardContent sx={{ flex: 1, pb: 1 }}>
        {/* texto do mock sempre como nó de texto — nunca HTML */}
        <Typography variant="subtitle2" sx={{ fontWeight: 600 }}>
          {name}
        </Typography>
        {facts.length > 0 && (
          <Typography variant="caption" color="text.secondary" sx={{ display: "block", mt: 0.25 }}>
            {facts.join(" · ")}
          </Typography>
        )}
        <Typography variant="h6" sx={{ mt: 0.75, fontWeight: 700 }}>
          {formatBrl(item.price)}
        </Typography>
        {options.length > 0 && (
          <Box sx={{ display: "flex", flexWrap: "wrap", gap: 0.5, mt: 1 }}>
            {options.map((o, i) => (
              <Chip key={i} size="small" variant="outlined" label={o} />
            ))}
            {extra > 0 && <Chip size="small" label={`+${extra}`} />}
          </Box>
        )}
      </CardContent>
      <CardActions sx={{ pt: 0 }}>
        {/* sem ação por enquanto (laboratório de demonstração) */}
        <Button size="small" variant="contained" startIcon={<ShoppingCartOutlinedIcon />} onClick={() => undefined}>
          Comprar
        </Button>
      </CardActions>
    </Card>
  );
}

export function VehicleCards({ data }: { data: VehicleListData }) {
  return (
    <Box sx={{ width: "100%" }}>
      {data.title && (
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
          {data.title}
        </Typography>
      )}
      <Box sx={{ display: "grid", gap: 1.5, gridTemplateColumns: "repeat(auto-fill, minmax(230px, 1fr))" }}>
        {data.items.map((item, i) => (
          <VehicleCard key={item.id ?? i} item={item} />
        ))}
      </Box>
    </Box>
  );
}
