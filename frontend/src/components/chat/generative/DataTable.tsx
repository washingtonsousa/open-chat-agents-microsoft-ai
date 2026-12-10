"use client";

import { Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from "@mui/material";
import type { TableData } from "./schemas";

export function DataTable({ data }: { data: TableData }) {
  return (
    <Box sx={{ width: "100%" }}>
      {data.title && (
        <Typography variant="subtitle1" sx={{ fontWeight: 600, mb: 1 }}>
          {data.title}
        </Typography>
      )}
      <TableContainer component={Paper} variant="outlined" sx={{ overflowX: "auto", borderRadius: 2 }}>
        <Table size="small">
          <TableHead>
            <TableRow>
              {data.columns.map((c, i) => (
                <TableCell key={i} sx={{ fontWeight: 600, whiteSpace: "nowrap" }}>
                  {c}
                </TableCell>
              ))}
            </TableRow>
          </TableHead>
          <TableBody>
            {data.rows.map((row, r) => (
              <TableRow key={r}>
                {data.columns.map((_, c) => (
                  <TableCell key={c} sx={{ maxWidth: 260, overflow: "hidden", textOverflow: "ellipsis" }}>
                    {row[c] ?? ""}
                  </TableCell>
                ))}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
      {data.truncated && (
        <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5, display: "block" }}>
          Tabela reduzida aos limites (10 colunas, 50 linhas).
        </Typography>
      )}
    </Box>
  );
}
