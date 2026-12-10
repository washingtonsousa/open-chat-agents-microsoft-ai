"use client";

import { useEffect, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogContent,
  DialogTitle,
  IconButton,
  List,
  ListItem,
  ListItemButton,
  ListItemText,
  MenuItem,
  TextField,
  Typography,
} from "@mui/material";
import CloseIcon from "@mui/icons-material/Close";
import DeleteIcon from "@mui/icons-material/Delete";
import { skillSourceApi } from "@/services/api";
import type { CatalogResponse, Skill, SkillSource } from "@/types";
import { ImportSkillDialog } from "./ImportSkillDialog";

interface Props {
  isAdmin: boolean;
  onImported: (skill: Skill) => void;
  onClose: () => void;
}

export function SkillCatalogDialog({ isAdmin, onImported, onClose }: Props) {
  const [sources, setSources] = useState<SkillSource[]>([]);
  const [sourceId, setSourceId] = useState("");
  const [catalog, setCatalog] = useState<CatalogResponse | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [importUrl, setImportUrl] = useState<string | null>(null);
  const [newRepo, setNewRepo] = useState("");

  useEffect(() => {
    skillSourceApi
      .list()
      .then((res) => {
        setSources(res.sources);
        if (res.sources.length > 0) setSourceId(res.sources[0].id);
      })
      .catch((e) => setError(e instanceof Error ? e.message : "Erro ao carregar fontes."));
  }, []);

  useEffect(() => {
    if (!sourceId) {
      setCatalog(null);
      return;
    }
    setLoading(true);
    setError(null);
    skillSourceApi
      .skills(sourceId)
      .then(setCatalog)
      .catch((e) => {
        setCatalog(null);
        setError(e instanceof Error ? e.message : "Erro ao listar skills da fonte.");
      })
      .finally(() => setLoading(false));
  }, [sourceId]);

  async function addSource() {
    setError(null);
    try {
      const created = await skillSourceApi.create(newRepo.trim());
      setSources((prev) => [...prev, created]);
      setSourceId(created.id);
      setNewRepo("");
    } catch (e) {
      setError(e instanceof Error ? e.message : "Erro ao adicionar a fonte.");
    }
  }

  async function removeSource(id: string) {
    setError(null);
    try {
      await skillSourceApi.delete(id);
      const rest = sources.filter((s) => s.id !== id);
      setSources(rest);
      if (sourceId === id) setSourceId(rest[0]?.id ?? "");
    } catch (e) {
      setError(e instanceof Error ? e.message : "Erro ao remover a fonte.");
    }
  }

  return (
    <>
      <Dialog open onClose={onClose} fullWidth maxWidth="md">
        <DialogTitle sx={{ display: "flex", alignItems: "center", justifyContent: "space-between" }}>
          Catálogo de skills
          <IconButton onClick={onClose} size="small">
            <CloseIcon fontSize="small" />
          </IconButton>
        </DialogTitle>
        <DialogContent dividers>
          {error && (
            <Alert severity="error" sx={{ mb: 2 }}>
              {error}
            </Alert>
          )}

          {sources.length === 0 ? (
            <Typography variant="body2" color="text.secondary" sx={{ mb: 2 }}>
              Nenhuma fonte cadastrada.{" "}
              {isAdmin ? "Adicione um repositório do GitHub abaixo." : "Peça a um administrador para cadastrar uma fonte."}
            </Typography>
          ) : (
            <Box sx={{ display: "flex", gap: 1, alignItems: "center", mb: 2 }}>
              <TextField select size="small" fullWidth label="Fonte" value={sourceId} onChange={(e) => setSourceId(e.target.value)}>
                {sources.map((s) => (
                  <MenuItem key={s.id} value={s.id}>
                    {s.name} — {s.repo_url}
                  </MenuItem>
                ))}
              </TextField>
              {isAdmin && sourceId && (
                <IconButton title="Remover fonte" onClick={() => removeSource(sourceId)}>
                  <DeleteIcon fontSize="small" />
                </IconButton>
              )}
            </Box>
          )}

          {catalog?.outdated && (
            <Alert severity="warning" sx={{ mb: 2 }}>
              O GitHub está indisponível ou limitou as requisições; esta lista pode estar desatualizada.
            </Alert>
          )}

          {loading ? (
            <Typography variant="body2">Carregando skills...</Typography>
          ) : catalog ? (
            catalog.skills.length === 0 ? (
              <Typography variant="body2" color="text.secondary">
                Nenhuma skill válida encontrada nesta fonte.
              </Typography>
            ) : (
              <List dense sx={{ maxHeight: 360, overflow: "auto" }}>
                {catalog.skills.map((s) => (
                  <ListItem key={s.url} disablePadding>
                    <ListItemButton onClick={() => setImportUrl(s.url)}>
                      <ListItemText
                        primary={s.name}
                        secondary={s.description}
                        slotProps={{
                          primary: { sx: { fontWeight: 500, fontSize: 14 } },
                          secondary: { sx: { fontSize: 12 }, noWrap: true },
                        }}
                      />
                    </ListItemButton>
                  </ListItem>
                ))}
              </List>
            )
          ) : null}

          {isAdmin && (
            <Box sx={{ display: "flex", gap: 1, mt: 2 }}>
              <TextField
                size="small"
                fullWidth
                label="Adicionar fonte (repositório GitHub)"
                placeholder="https://github.com/<dono>/<repo>"
                value={newRepo}
                onChange={(e) => setNewRepo(e.target.value)}
              />
              <Button variant="outlined" disabled={!newRepo.trim()} onClick={addSource}>
                Adicionar
              </Button>
            </Box>
          )}
        </DialogContent>
      </Dialog>

      {importUrl && (
        <ImportSkillDialog
          initialUrl={importUrl}
          onClose={() => setImportUrl(null)}
          onImported={(skill) => {
            setImportUrl(null);
            onImported(skill);
          }}
        />
      )}
    </>
  );
}
