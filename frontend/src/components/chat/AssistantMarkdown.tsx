"use client";

import { memo, useState } from "react";
import { Box, IconButton, Tooltip, Typography } from "@mui/material";
import ContentCopyIcon from "@mui/icons-material/ContentCopy";
import CheckIcon from "@mui/icons-material/Check";
import ReactMarkdown from "react-markdown";
import { Prism as SyntaxHighlighter } from "react-syntax-highlighter";
import { oneDark } from "react-syntax-highlighter/dist/esm/styles/prism";
import remarkGfm from "remark-gfm";

function CopyButton({ code }: { code: string }) {
  const [copied, setCopied] = useState(false);

  function handleCopy() {
    navigator.clipboard.writeText(code);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  }

  return (
    <Tooltip title={copied ? "Copiado!" : "Copiar código"}>
      <IconButton
        size="small"
        onClick={handleCopy}
        sx={{ position: "absolute", top: 6, right: 6, color: "grey.300", bgcolor: "grey.800", "&:hover": { bgcolor: "grey.700" } }}
      >
        {copied ? <CheckIcon sx={{ fontSize: 14 }} /> : <ContentCopyIcon sx={{ fontSize: 14 }} />}
      </IconButton>
    </Tooltip>
  );
}

const headingSx = { fontWeight: 600, lineHeight: 1.35, mt: 1.5, mb: 0.75, "&:first-of-type": { mt: 0 } } as const;

/**
 * Markdown do assistente. É o mesmo componente durante o streaming e depois do fim da resposta, para que
 * o texto não mude de layout quando a mensagem é persistida. O react-markdown reconstrói a árvore a cada
 * atualização, então markdown ainda não fechado (lista ou negrito pela metade) não quebra nada.
 */
function AssistantMarkdownImpl({ text }: { text: string }) {
  return (
    <Box sx={{ fontSize: 14, lineHeight: 1.6, minWidth: 0, overflowWrap: "anywhere" }}>
      <ReactMarkdown
        remarkPlugins={[remarkGfm]}
        components={{
          code({ className, children, ...props }) {
            const match = /language-(\w+)/.exec(className ?? "");
            const code = String(children).replace(/\n$/, "");
            const isBlock = !!match || code.includes("\n");

            if (isBlock) {
              return (
                <Box sx={{ position: "relative", my: 1, borderRadius: 2, overflow: "hidden", fontSize: 12 }}>
                  <CopyButton code={code} />
                  <SyntaxHighlighter
                    style={oneDark}
                    language={match?.[1] ?? "text"}
                    PreTag="div"
                    customStyle={{ margin: 0, borderRadius: "0.5rem", paddingTop: "2rem" }}
                  >
                    {code}
                  </SyntaxHighlighter>
                </Box>
              );
            }

            return (
              <Box
                component="code"
                sx={{ bgcolor: "grey.200", px: 0.75, py: 0.25, borderRadius: 1, fontSize: 12, fontFamily: "monospace" }}
                {...props}
              >
                {children}
              </Box>
            );
          },
          p({ children }) {
            return (
              <Typography variant="body2" component="p" sx={{ mb: 1, "&:last-child": { mb: 0 } }}>
                {children}
              </Typography>
            );
          },
          ul({ children }) {
            return <Box component="ul" sx={{ listStyle: "disc", pl: 2.5, mb: 1, "&:last-child": { mb: 0 } }}>{children}</Box>;
          },
          ol({ children }) {
            return <Box component="ol" sx={{ listStyle: "decimal", pl: 2.5, mb: 1, "&:last-child": { mb: 0 } }}>{children}</Box>;
          },
          strong({ children }) {
            return <Box component="strong" sx={{ fontWeight: 600 }}>{children}</Box>;
          },
          a({ href, children }) {
            return (
              <a href={href} target="_blank" rel="noopener noreferrer" style={{ color: "inherit" }}>
                {children}
              </a>
            );
          },
          h1({ children }) {
            return <Typography variant="subtitle1" component="h3" sx={{ ...headingSx, fontSize: 17 }}>{children}</Typography>;
          },
          h2({ children }) {
            return <Typography variant="subtitle1" component="h4" sx={{ ...headingSx, fontSize: 16 }}>{children}</Typography>;
          },
          h3({ children }) {
            return <Typography variant="subtitle2" component="h5" sx={{ ...headingSx, fontSize: 15 }}>{children}</Typography>;
          },
          h4({ children }) {
            return <Typography variant="subtitle2" component="h6" sx={{ ...headingSx, fontSize: 14 }}>{children}</Typography>;
          },
          blockquote({ children }) {
            return (
              <Box
                component="blockquote"
                sx={{ m: 0, my: 1, pl: 1.5, borderLeft: 3, borderColor: "divider", color: "text.secondary", "&:last-child": { mb: 0 } }}
              >
                {children}
              </Box>
            );
          },
          hr() {
            return <Box component="hr" sx={{ border: 0, borderTop: 1, borderColor: "divider", my: 1.5 }} />;
          },
          table({ children }) {
            return (
              <Box sx={{ overflowX: "auto", my: 1, borderRadius: 1, border: 1, borderColor: "divider", "&:last-child": { mb: 0 } }}>
                <Box component="table" sx={{ borderCollapse: "collapse", width: "100%", fontSize: 13 }}>
                  {children}
                </Box>
              </Box>
            );
          },
          th({ children, style }) {
            return (
              <Box
                component="th"
                style={style}
                sx={{ bgcolor: "action.hover", fontWeight: 600, textAlign: "left", px: 1.25, py: 0.75, borderBottom: 1, borderColor: "divider", whiteSpace: "nowrap" }}
              >
                {children}
              </Box>
            );
          },
          td({ children, style }) {
            return (
              <Box
                component="td"
                style={style}
                sx={{ px: 1.25, py: 0.75, borderTop: 1, borderColor: "divider", verticalAlign: "top" }}
              >
                {children}
              </Box>
            );
          },
        }}
      >
        {text}
      </ReactMarkdown>
    </Box>
  );
}

export const AssistantMarkdown = memo(AssistantMarkdownImpl);
