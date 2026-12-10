"use client";

import { FormEvent, useRef, useState } from "react";
import { Box, Chip, CircularProgress, IconButton, List, ListItemButton, ListItemText, Paper, Tooltip, Typography } from "@mui/material";
import SendIcon from "@mui/icons-material/Send";
import ImageIcon from "@mui/icons-material/Image";
import CloseIcon from "@mui/icons-material/Close";
import AutoFixHighIcon from "@mui/icons-material/AutoFixHigh";
import { skillApi, type ChatImageAttachment } from "@/services/api";
import type { Skill } from "@/types";

interface Props {
  onSend: (message: string, image?: ChatImageAttachment, skillIds?: string[]) => void;
  disabled?: boolean;
}

const MAX_SKILLS = 3;
const SLASH_PATTERN = /^\/(\S*)$/;

export function ChatInput({ onSend, disabled }: Props) {
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const fileInputRef = useRef<HTMLInputElement>(null);
  const [image, setImage] = useState<ChatImageAttachment | null>(null);
  const [preview, setPreview] = useState<string | null>(null);

  // Paleta "/": `query` é o texto depois da barra (null = fechada); `dismissed` é o Esc até o texto mudar.
  const [query, setQuery] = useState<string | null>(null);
  const [dismissed, setDismissed] = useState(false);
  const [active, setActive] = useState(0);
  const [skills, setSkills] = useState<Skill[] | null>(null);
  const [skillsLoading, setSkillsLoading] = useState(false);
  const [skillsError, setSkillsError] = useState(false);
  const [chips, setChips] = useState<Skill[]>([]);

  const open = query !== null && !dismissed;
  const atLimit = chips.length >= MAX_SKILLS;
  const filtered = (skills ?? []).filter((s) => s.name.toLowerCase().includes((query ?? "").toLowerCase()));
  const isDisabled = (s: Skill) => atLimit || chips.some((c) => c.id === s.id);
  // itens já escolhidos (ou tudo, no limite) não são selecionáveis: o destaque pula esses itens
  const enabledIdx = filtered.flatMap((s, i) => (isDisabled(s) ? [] : [i]));
  const current = enabledIdx.includes(active) ? active : (enabledIdx[0] ?? -1);

  async function loadSkills() {
    if (skills || skillsLoading) return;
    setSkillsLoading(true);
    setSkillsError(false);
    try {
      setSkills((await skillApi.list()).skills);
    } catch {
      setSkillsError(true);
    } finally {
      setSkillsLoading(false);
    }
  }

  function handleChange(e: React.ChangeEvent<HTMLTextAreaElement>) {
    const match = SLASH_PATTERN.exec(e.target.value);
    setDismissed(false);
    setActive(0);
    if (match) {
      setQuery(match[1]);
      void loadSkills();
    } else {
      setQuery(null);
    }
  }

  function choose(skill: Skill) {
    if (atLimit || chips.some((c) => c.id === skill.id)) return;
    setChips((prev) => [...prev, skill]);
    if (textareaRef.current) textareaRef.current.value = "";
    setQuery(null);
    textareaRef.current?.focus();
  }

  function handleSubmit(e: FormEvent) {
    e.preventDefault();
    const value = textareaRef.current?.value.trim();
    if (!value) return;
    onSend(value, image ?? undefined, chips.length > 0 ? chips.map((c) => c.id) : undefined);
    if (textareaRef.current) textareaRef.current.value = "";
    setQuery(null);
    setChips([]);
    clearImage();
  }

  function handleKeyDown(e: React.KeyboardEvent<HTMLTextAreaElement>) {
    if (e.nativeEvent.isComposing) return;

    if (open) {
      if (e.key === "Escape") {
        e.preventDefault();
        setDismissed(true);
        return;
      }
      if (filtered.length > 0) {
        if ((e.key === "ArrowDown" || e.key === "ArrowUp") && enabledIdx.length > 0) {
          e.preventDefault();
          const pos = enabledIdx.indexOf(current);
          const step = e.key === "ArrowDown" ? 1 : -1;
          setActive(enabledIdx[(pos + step + enabledIdx.length) % enabledIdx.length]);
          return;
        }
        if (e.key === "Enter" || e.key === "Tab") {
          e.preventDefault();
          if (current >= 0) choose(filtered[current]);
          return;
        }
      }
    }

    if (e.key === "Enter" && !e.shiftKey) {
      e.preventDefault();
      handleSubmit(e as unknown as FormEvent);
    }
  }

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;

    const reader = new FileReader();
    reader.onload = () => {
      const dataUrl = reader.result as string;
      const base64 = dataUrl.split(",")[1] ?? "";
      setImage({ base64, contentType: file.type });
      setPreview(dataUrl);
    };
    reader.readAsDataURL(file);
  }

  function clearImage() {
    setImage(null);
    setPreview(null);
  }

  return (
    <Paper
      component="form"
      onSubmit={handleSubmit}
      elevation={3}
      sx={{ position: "relative", display: "flex", flexDirection: "column", gap: 1, p: 1.5, m: 2, mt: 0, borderRadius: 4 }}
    >
      {open && (
        <Paper
          elevation={8}
          role="listbox"
          aria-label="Skills"
          sx={{ position: "absolute", left: 0, right: 0, bottom: "100%", mb: 1, maxHeight: 260, overflowY: "auto", borderRadius: 3, zIndex: 10 }}
        >
          {skillsLoading && (
            <Box sx={{ p: 2, display: "flex", justifyContent: "center" }}>
              <CircularProgress size={18} />
            </Box>
          )}
          {skillsError && (
            <Typography variant="body2" color="error" sx={{ p: 1.5 }}>
              Não foi possível carregar as skills. Você ainda pode enviar a mensagem normalmente.
            </Typography>
          )}
          {!skillsLoading && !skillsError && filtered.length === 0 && (
            <Typography variant="body2" color="text.secondary" sx={{ p: 1.5 }}>
              Nenhuma skill encontrada
            </Typography>
          )}
          {atLimit && filtered.length > 0 && (
            <Typography variant="caption" color="warning.main" sx={{ px: 1.5, pt: 1, display: "block" }}>
              Limite de {MAX_SKILLS} skills por mensagem atingido.
            </Typography>
          )}
          {!skillsError && filtered.length > 0 && (
            <List dense disablePadding>
              {filtered.map((s, i) => {
                const already = chips.some((c) => c.id === s.id);
                return (
                  <ListItemButton
                    key={s.id}
                    role="option"
                    selected={i === current}
                    disabled={isDisabled(s)}
                    onMouseDown={(e) => e.preventDefault()}
                    onClick={() => choose(s)}
                  >
                    <ListItemText
                      primary={
                        <Box sx={{ display: "flex", alignItems: "center", gap: 1 }}>
                          <span>/{s.name}</span>
                          {s.is_imported && <Chip label="importada" size="small" color="warning" sx={{ height: 18, fontSize: 11 }} />}
                          {already && <Chip label="já escolhida" size="small" sx={{ height: 18, fontSize: 11 }} />}
                        </Box>
                      }
                      secondary={s.description}
                      slotProps={{ secondary: { noWrap: true } }}
                    />
                  </ListItemButton>
                );
              })}
            </List>
          )}
        </Paper>
      )}
      {chips.length > 0 && (
        <Box sx={{ display: "flex", flexWrap: "wrap", gap: 0.75 }}>
          {chips.map((c) => (
            <Chip
              key={c.id}
              size="small"
              color={c.is_imported ? "warning" : "primary"}
              variant="outlined"
              icon={<AutoFixHighIcon />}
              label={c.is_imported ? `${c.name} (importada)` : c.name}
              onDelete={() => setChips((prev) => prev.filter((x) => x.id !== c.id))}
            />
          ))}
        </Box>
      )}
      {preview && (
        <Box sx={{ position: "relative", width: 72, height: 72 }}>
          <Box
            component="img"
            src={preview}
            alt="Imagem anexada"
            sx={{ width: 72, height: 72, objectFit: "cover", borderRadius: 2, border: "1px solid", borderColor: "divider" }}
          />
          <IconButton
            size="small"
            onClick={clearImage}
            sx={{ position: "absolute", top: -8, right: -8, bgcolor: "grey.700", color: "white", "&:hover": { bgcolor: "grey.900" }, width: 20, height: 20 }}
          >
            <CloseIcon sx={{ fontSize: 12 }} />
          </IconButton>
        </Box>
      )}
      <Box sx={{ display: "flex", alignItems: "flex-end", gap: 1 }}>
        <input ref={fileInputRef} type="file" accept="image/*" hidden onChange={handleFileChange} />
        <Tooltip title="Anexar imagem">
          <span>
            <IconButton onClick={() => fileInputRef.current?.click()} disabled={disabled}>
              <ImageIcon fontSize="small" />
            </IconButton>
          </span>
        </Tooltip>
        <Box
          component="textarea"
          ref={textareaRef}
          rows={1}
          placeholder="Digite sua mensagem... (Enter para enviar, / para skills)"
          disabled={disabled}
          onChange={handleChange}
          onKeyDown={handleKeyDown}
          sx={{
            flex: 1,
            resize: "none",
            border: "none",
            outline: "none",
            bgcolor: "transparent",
            fontFamily: "inherit",
            fontSize: 14,
            px: 1,
            py: 1,
            maxHeight: 160,
            overflowY: "auto",
            "&:disabled": { opacity: 0.5 },
          }}
        />
        <IconButton type="submit" color="primary" disabled={disabled} sx={{ bgcolor: "primary.main", color: "white", "&:hover": { bgcolor: "primary.dark" }, "&.Mui-disabled": { bgcolor: "grey.300" } }}>
          <SendIcon fontSize="small" />
        </IconButton>
      </Box>
    </Paper>
  );
}
