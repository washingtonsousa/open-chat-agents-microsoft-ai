"use client";

import { Box, Card, CardContent, Typography } from "@mui/material";
import type { FinancingData } from "./schemas";
import { formatBrl } from "./safe";
import { LabImage } from "./LabImage";

function Row({ label, value, strong }: { label: string; value: string; strong?: boolean }) {
  return (
    <Box sx={{ display: "flex", justifyContent: "space-between", gap: 2, py: 0.25 }}>
      <Typography variant="body2" color="text.secondary">
        {label}
      </Typography>
      <Typography variant="body2" sx={{ fontWeight: strong ? 700 : 400 }}>
        {value}
      </Typography>
    </Box>
  );
}

export function FinancingSummary({ data }: { data: FinancingData }) {
  const vehicle = data.vehicle;
  const name = vehicle ? [vehicle.brand, vehicle.model, vehicle.trim, vehicle.year].filter(Boolean).join(" ") : null;
  return (
    <Card variant="outlined" sx={{ borderRadius: 2, maxWidth: 520, overflow: "hidden" }}>
      {vehicle && <LabImage imageKey={vehicle.image} height={130} />}
      <CardContent>
        <Typography variant="subtitle1" sx={{ fontWeight: 600 }}>
          Simulação de financiamento
        </Typography>
        {name && (
          <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
            {name}
          </Typography>
        )}
        <Typography variant="h5" sx={{ fontWeight: 700 }}>
          {data.months}x de {formatBrl(data.installment)}
        </Typography>
        <Box sx={{ mt: 1 }}>
          <Row label="Preço do veículo" value={formatBrl(data.price)} />
          <Row label="Entrada" value={formatBrl(data.down_payment)} />
          <Row label="Valor financiado" value={formatBrl(data.financed)} />
          {data.monthly_rate_percent != null && <Row label="Taxa mensal" value={`${data.monthly_rate_percent.toLocaleString("pt-BR")}% a.m.`} />}
          <Row label="Total pago" value={formatBrl(data.total_paid)} strong />
        </Box>
        {data.note && (
          <Typography variant="caption" color="text.secondary" sx={{ display: "block", mt: 1 }}>
            {data.note}
          </Typography>
        )}
      </CardContent>
    </Card>
  );
}
