## Why

Hoje uma skill só atua se estiver anexada ao agente, e então entra em todo turno. Não há como aplicar uma skill pontualmente numa mensagem ("revise este código com `code-review`") sem editar o agente. Digitar `/` no chat é o gesto esperado para isso, e agora que existem skills importadas e um catálogo, a lista de skills a escolher fica grande demais para depender de anexos.

## What Changes

- Ao digitar `/` no início da mensagem, o chat abre uma paleta com as skills (filtro enquanto digita, selo "importada", navegação por teclado). Escolher uma skill a vira um chip acima do campo de texto; é possível escolher até 3.
- O corpo do chat ganha `skill_ids` (em `/chat/stream`) e `forwardedProps.skillIds` (em `/chat/agui`). O servidor valida que as skills existem e, **só naquele turno**, acrescenta o conteúdo delas ao prompt como mensagem de sistema.
- A mensagem do usuário guarda os nomes das skills usadas (cópia do nome no momento do uso) e o histórico mostra o chip "skill: nome" na bolha.
- Skills anexadas ao agente continuam como estão; esta change não as altera.
- `MessageResponse` ganha o campo aditivo `skills` (lista de nomes, sempre presente). Consumidores remotos do `/chat/stream` que ignoram campos desconhecidos não são afetados.

## Capabilities

### New Capabilities
- `skill-slash-invocation`: aplicar skills a um único turno de chat pelo servidor (entrada, validação, injeção, persistência da referência).
- `chat-slash-palette`: paleta `/` no campo de mensagem do chat, chips e exibição no histórico.

### Modified Capabilities

## Impact

- Backend: coluna nova em `messages` (migration), `ChatService`/`ChatController`/DTOs, leitura de `forwardedProps` no endpoint AG-UI.
- Frontend: `ChatInput`, `ChatWindow`, `MessageBubble`, `services/api.ts`, tipos.
- Docs: `spec.md` e `CLAUDE.md`.
- Sem mudança no schema de skills nem nos agentes.
