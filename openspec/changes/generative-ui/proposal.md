## Why

O chat hoje só mostra texto em markdown e um cartão "a ferramenta X rodou". Para respostas estruturadas (opções de hotel, comparativos, listas com link) o modelo precisa poder pedir componentes reais de interface, não texto. O change `agui-chat-stream` já entrega o transporte (eventos de tool call ao vivo); falta o contrato do que o modelo pode desenhar e o frontend que o renderiza com segurança.

## What Changes

- Novo grupo de tools nativas **"Interface gerada"** (`generative-ui`, uma entrada na tela de Servidores MCP, como Data e hora): `show_cards` e `show_table`. Cada uma valida os argumentos por schema no servidor e devolve o JSON normalizado como resultado.
- O frontend ganha um **registry** `tipo → componente MUI` (`card_list`, `table`). Quando um resultado de tool de UI chega no stream, o cartão de atividade dá lugar ao componente.
- O JSON é validado de novo no cliente (Zod). Se for inválido ou de tipo desconhecido, cai num fallback (cartão de atividade com o erro e o JSON expansível), nunca quebra a tela.
- Segurança: links só `https`, abertos com `rel="noopener noreferrer"`; imagens só `https`; textos renderizados como texto (sem HTML).
- Antes de implementar a UI, uma **validação com os modelos locais** (`qwen3-vl:8b`, `gemma4:12b`): medir se chamam as tools de UI com argumentos válidos.
- **Fora de escopo (segunda etapa):** persistir a UI no histórico. Nesta etapa a UI é ao vivo; ao reabrir a conversa só o texto aparece.

## Capabilities

### New Capabilities
- `generative-ui-tools`: tools nativas de UI no backend (catálogo, schema, validação, limites) e sua atribuição a agentes.
- `generative-ui-rendering`: registry de componentes no frontend, validação no cliente, fallback e regras de segurança de links e imagens.

### Modified Capabilities

## Impact

- Backend: novo `GenerativeUiToolProvider` em `Infrastructure/BuiltInTools`, nova linha no seed de `McpServerService`, registro no DI (`Program.cs`).
- Frontend: `components/chat/generative/` (registry, `CardList`, `DataTable`), dependência nova `zod`, ajustes em `ChatWindow`/`ToolActivity`.
- Docs: `spec.md` e `CLAUDE.md`.
- Sem mudança no contrato de `/chat/stream` nem no banco.
