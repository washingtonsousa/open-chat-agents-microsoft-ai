"use client";

import { useEffect, useState } from "react";
import {
  Alert,
  Box,
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
  Typography,
} from "@mui/material";
import ReactMarkdown from "react-markdown";
import remarkGfm from "remark-gfm";
import { skillApi } from "@/services/api";
import type { Skill, SkillImportPreview } from "@/types";

interface Props {
  /** When set (catalog flow), the preview loads immediately for this URL. */
  initialUrl?: string;
  onImported: (skill: Skill) => void;
  onClose: () => void;
}

/** Two-step import: preview what the server fetched, then explicitly confirm (optionally renaming). */
export function ImportSkillDialog({ initialUrl, onImported, onClose }: Props) {
  const [url, setUrl] = useState(initialUrl ?? "");
  const [preview, setPreview] = useState<SkillImportPreview | null>(null);
  const [name, setName] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function loadPreview(target: string) {
    setLoading(true);
    setError(null);
    try {
      const p = await skillApi.previewImport(target.trim());
      setPreview(p);
      setName(p.name);
    } catch (e) {
      setPreview(null);
      setError(e instanceof Error ? e.message : "Erro ao buscar a skill.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    if (initialUrl) void loadPreview(initialUrl);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [initialUrl]);

  async function confirm() {
    if (!preview) return;
    setLoading(true);
    setError(null);
    try {
      const skill = await skillApi.import(preview.source_url, name.trim() !== preview.name ? name.trim() : undefined);
      onImported(skill);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Erro ao importar a skill.");
      // a conflict (or any failure) keeps the preview so the user can pick another name
    } finally {
      setLoading(false);
    }
  }

  const nameStillConflicts = preview?.name_conflict && name.trim() === preview.name;

  return (
    <Dialog open onClose={onClose} fullWidth maxWidth="md">
      <DialogTitle>Importar skill do GitHub</DialogTitle>
      <DialogContent dividers>
        <Stack spacing={2}>
          {!initialUrl && (
            <Box sx={{ display: "flex", gap: 1 }}>
              <TextField
                size="small"
                fullWidth
                label="URL do SKILL.md"
                placeholder="https://github.com/<dono>/<repo>/blob/main/<pasta>/SKILL.md"
                value={url}
                onChange={(e) => setUrl(e.target.value)}
              />
              <Button variant="outlined" disabled={loading || !url.trim()} onClick={() => loadPreview(url)}>
                Pré-visualizar
              </Button>
            </Box>
          )}

          {loading && !preview && <Typography variant="body2">Buscando...</Typography>}
          {error && <Alert severity="error">{error}</Alert>}

          {preview && (
            <>
              <Alert severity="warning">
                Este conteúdo vem de terceiros e será injetado no prompt do agente ao qual você anexar a skill.
                Leia antes de importar.
              </Alert>
              {preview.bundled_files_notice && <Alert severity="info">{preview.bundled_files_notice}</Alert>}
              {preview.name_conflict && (
                <Alert severity="warning">Já existe uma skill com o nome &quot;{preview.name}&quot;. Escolha outro nome.</Alert>
              )}
              <TextField size="small" label="Nome" value={name} onChange={(e) => setName(e.target.value)} />
              <Typography variant="caption" color="text.secondary">
                Origem: {preview.source_url}
              </Typography>
              {preview.description && <Typography variant="body2">{preview.description}</Typography>}
              <Box sx={{ fontSize: 13, lineHeight: 1.6, maxHeight: 320, overflow: "auto", border: 1, borderColor: "divider", borderRadius: 1, p: 2 }}>
                <ReactMarkdown remarkPlugins={[remarkGfm]}>{preview.content}</ReactMarkdown>
              </Box>
            </>
          )}
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button color="inherit" onClick={onClose}>
          Cancelar
        </Button>
        <Button variant="contained" disabled={!preview || loading || !name.trim() || !!nameStillConflicts} onClick={confirm}>
          {loading && preview ? "Importando..." : "Importar"}
        </Button>
      </DialogActions>
    </Dialog>
  );
}
