"use client";

import { useEffect, useLayoutEffect, useRef, useState } from "react";
import { Alert, Box, Fab, Typography } from "@mui/material";
import KeyboardArrowDownIcon from "@mui/icons-material/KeyboardArrowDown";
import { chatApi, type ChatImageAttachment } from "@/services/api";
import type { Message, ToolPart, TurnPart } from "@/types";
import { ChatInput } from "./ChatInput";
import { AssistantTurn } from "./AssistantTurn";
import { MessageBubble } from "./MessageBubble";
import { isRenderableUi } from "./generative/GenerativeUi";

/** Distância do fim (px) até onde o chat ainda acompanha a resposta em geração. */
const FOLLOW_THRESHOLD_PX = 80;

function isToolError(content: string): boolean {
  try {
    return JSON.parse(content)?.isError === true;
  } catch {
    return false;
  }
}

interface Props {
  sessionId: string;
}

export function ChatWindow({ sessionId }: Props) {
  const [messages, setMessages] = useState<Message[]>([]);
  const [parts, setPartsState] = useState<TurnPart[] | null>(null);
  // Turno (texto + UI gerada, na ordem em que chegou) guardado só em memória por id da mensagem do assistente,
  // apenas quando teve cards/tabelas. Trocar de sessão ou recarregar limpa — o histórico persistido tem só texto.
  const [turnByMessageId, setTurnByMessageId] = useState<Record<string, TurnPart[]>>({});
  // O ref é atualizado de forma síncrona (não num efeito): o fim do turno pode chegar no mesmo bloco do
  // último resultado de tool, antes de o React confirmar o estado, e a UI do turno precisa estar completa.
  const partsRef = useRef<TurnPart[] | null>(null);
  const setParts = (next: TurnPart[] | null | ((prev: TurnPart[] | null) => TurnPart[] | null)) => {
    const value = typeof next === "function" ? next(partsRef.current) : next;
    partsRef.current = value;
    setPartsState(value);
  };
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const scrollRef = useRef<HTMLDivElement>(null);
  const contentRef = useRef<HTMLDivElement>(null);
  // verdadeiro enquanto o usuário está perto do fim: só então o chat acompanha o conteúdo novo
  const followRef = useRef(true);
  // posição para onde o próprio chat rolou por último; o conteúdo só cresce, então estar acima dela significa
  // que o usuário subiu (mesmo antes de o evento de scroll ser entregue)
  const lastAutoTopRef = useRef(0);
  const [showJump, setShowJump] = useState(false);

  function scrollToEnd(behavior: ScrollBehavior) {
    const el = scrollRef.current;
    if (el) el.scrollTo({ top: el.scrollHeight, behavior });
  }

  function followIfNeeded() {
    const el = scrollRef.current;
    if (!el || !followRef.current) return;
    if (el.scrollTop < lastAutoTopRef.current - 4) {
      followRef.current = false;
      setShowJump(true);
      return;
    }
    scrollToEnd("auto");
    lastAutoTopRef.current = el.scrollTop;
  }

  function handleScroll() {
    const el = scrollRef.current;
    if (!el) return;
    const near = el.scrollHeight - el.scrollTop - el.clientHeight <= FOLLOW_THRESHOLD_PX;
    followRef.current = near;
    if (near) lastAutoTopRef.current = el.scrollTop;
    setShowJump((prev) => (prev === !near ? prev : !near));
  }

  function followEnd() {
    followRef.current = true;
    lastAutoTopRef.current = 0;
    setShowJump(false);
  }

  useEffect(() => {
    setMessages([]);
    setParts(null);
    setTurnByMessageId({});
    setError(null);
    followEnd();
    chatApi
      .history(sessionId)
      .then((res) => setMessages(res.messages))
      .catch(() => setError("Não foi possível carregar o histórico."));
  }, [sessionId]);

  // acompanha o fim sem animação (a animação por token disputaria a posição com o gesto do usuário)
  useLayoutEffect(() => {
    followIfNeeded();
  }, [messages, parts]);

  // imagens dos cards e tabelas mudam a altura sem novo token: reaplica o acompanhamento se o usuário está no fim
  useEffect(() => {
    const content = contentRef.current;
    if (!content || typeof ResizeObserver === "undefined") return;
    const observer = new ResizeObserver(() => followIfNeeded());
    observer.observe(content);
    return () => observer.disconnect();
  }, []);

  async function handleSend(text: string, image?: ChatImageAttachment, skillIds?: string[]) {
    followEnd();
    setLoading(true);
    setError(null);
    setParts([]);

    const updateTool = (id: string, fn: (t: ToolPart) => ToolPart) =>
      setParts((prev) => (prev ?? []).map((p) => (p.kind === "tool" && p.id === id ? fn(p) : p)));

    try {
      await chatApi.stream(
        sessionId,
        text,
        {
          onUserMessage: (msg) => setMessages((prev) => [...prev, msg]),
          onTextDelta: (messageId, delta) =>
            setParts((prev) => {
              const list = prev ?? [];
              const last = list[list.length - 1];
              if (last?.kind === "text" && last.id === messageId)
                return [...list.slice(0, -1), { ...last, text: last.text + delta }];
              return [...list, { kind: "text", id: messageId, text: delta }];
            }),
          onToolStart: (id, name) =>
            setParts((prev) => [...(prev ?? []), { kind: "tool", id, name, args: "", status: "running" }]),
          onToolArgs: (id, delta) => updateTool(id, (t) => ({ ...t, args: t.args + delta })),
          onToolResult: (id, content) =>
            updateTool(id, (t) => ({ ...t, result: content, status: isToolError(content) ? "error" : "done" })),
          onDone: (msg) => {
            const turn = partsRef.current ?? [];
            if (turn.some((p) => p.kind === "tool" && isRenderableUi(p)))
              setTurnByMessageId((prev) => ({ ...prev, [msg.id]: turn }));
            setMessages((prev) => [...prev, msg]);
            setParts(null);
          },
          onRunError: (message) => {
            setError(message);
            setParts(null);
          },
        },
        image,
        skillIds
      );
    } catch (e) {
      setError(e instanceof Error ? e.message : "Erro ao enviar mensagem.");
    } finally {
      // nunca deixa cartão "em execução" para trás (erro, queda de conexão ou fim sem resposta)
      setParts(null);
      setLoading(false);
    }
  }

  return (
    <Box sx={{ display: "flex", flexDirection: "column", height: "100%" }}>
      <Box sx={{ position: "relative", flex: 1, minHeight: 0, display: "flex" }}>
        <Box ref={scrollRef} onScroll={handleScroll} sx={{ flex: 1, overflowY: "auto", px: 3, py: 3, overflowAnchor: "none" }}>
          <Box ref={contentRef} sx={{ display: "flex", flexDirection: "column", gap: 1.5 }}>
            {messages.length === 0 && !loading && (
              <Typography align="center" color="text.secondary" variant="body2" sx={{ mt: 8 }}>
                Nenhuma mensagem ainda. Diga olá!
              </Typography>
            )}
            {messages.map((m) =>
              turnByMessageId[m.id] ? (
                <AssistantTurn key={m.id} parts={turnByMessageId[m.id]} />
              ) : (
                <MessageBubble key={m.id} message={m} />
              )
            )}
            {parts !== null && (
              <AssistantTurn parts={parts} pending={parts.length === 0 || parts[parts.length - 1].kind === "tool"} />
            )}
            {error && <Alert severity="error">{error}</Alert>}
          </Box>
        </Box>
        {showJump && (
          <Fab
            size="small"
            variant="extended"
            color="primary"
            onClick={() => {
              followEnd();
              scrollToEnd("smooth");
            }}
            sx={{ position: "absolute", bottom: 12, left: "50%", transform: "translateX(-50%)", textTransform: "none" }}
          >
            <KeyboardArrowDownIcon fontSize="small" sx={{ mr: 0.5 }} />
            Ir para o fim
          </Fab>
        )}
      </Box>
      <ChatInput onSend={handleSend} disabled={loading} />
    </Box>
  );
}
