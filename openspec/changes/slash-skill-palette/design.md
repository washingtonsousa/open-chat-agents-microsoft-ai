## Context

O histórico de cada turno é reconstruído do banco (`ChatService.BuildMessagesAsync`) e o contexto de RAG já entra como `ChatRole.System` na posição 0, sem ser persistido. As skills anexadas entram no `Instructions` do agente (`ChatAgentFactory.BuildInstructions`). O corpo de `/chat/stream` é `ChatRequest` (snake_case); o AG-UI lê `RunAgentInput` em `ChatController.Agui` e hoje ignora `forwardedProps`. O `ChatInput` é um `<textarea>` não controlado (valor lido por ref) com Enter para enviar.

## Goals / Non-Goals

**Goals:**
- Aplicar skills a um turno sem mexer no agente, pelos dois endpoints de chat.
- Histórico fiel: mostra quais skills foram usadas, mesmo que a skill mude depois.
- Paleta acessível por teclado que nunca atrapalha o envio normal.

**Non-Goals:**
- Persistir o texto injetado das skills (só os nomes).
- Skills com argumentos, comandos além de skills (`/clear` etc.), ou invocação por texto livre (`/skill` no meio da frase).
- Aplicar skills nos sub-agentes (valem só para o agente em conversa).

## Decisions

1. **Injeção como mensagem de sistema do turno, não no `Instructions`.** `ChatService` insere `ChatMessage(System, "## Skill: nome\n conteúdo")` antes do histórico, junto do contexto de RAG. Como o histórico é remontado do banco, a skill vale só para aquele turno por construção, sem estado. Alternativa descartada: alterar `Instructions` do agente (exigiria clonar o agente por turno) ou reescrever o texto do usuário (poluiria o histórico e a moderação).
2. **Contrato.** `ChatRequest.SkillIds` (`skill_ids`, opcional) em `/chat/stream`; em `/chat/agui` lido de `forwardedProps.skillIds` (camelCase, como o resto do AG-UI), manualmente, pois o MVC é snake_case. Alternativa descartada: um campo novo no nível raiz do `RunAgentInput`, que o protocolo não prevê.
3. **Validação antes do stream.** Novo `SkillService.ResolveForTurnAsync(ids)`: remove duplicados, rejeita mais de 3 e ids inexistentes com `ApiException.BadRequest`/`NotFound`, e devolve as entidades. `ChatController` chama antes de abrir o SSE (mesmo ponto do `EnsureSessionAsync`), então nenhum evento nem mensagem é criado em caso de erro. `ChatService.StreamMessageAsync` recebe as skills já resolvidas.
4. **Persistência dos nomes.** Coluna `messages.UsedSkillNames` (`text[]`, não nula, vazia por padrão). Guardar o nome (cópia), não uma chave estrangeira, mantém o chip correto se a skill for renomeada ou apagada e evita junção. `MessageResponse.Skills` (`skills`) expõe a lista, sempre presente, inclusive nas mensagens do assistente (vazia). Campo aditivo: consumidores remotos que ignoram campos desconhecidos seguem funcionando; o formato dos eventos do `/chat/stream` não muda.
5. **Skill já anexada ao agente.** Se o id já estiver nas skills do agente, não é injetada de novo (evita duplicar), mas o chip e o nome gravado permanecem, para o histórico refletir o que o usuário pediu.
6. **Moderação** continua só sobre o texto digitado. O conteúdo da skill não é moderado (é conteúdo de admin/usuário autorizado ou importado com aviso).
7. **Paleta no frontend.** Detecção: o valor atual do textarea casa com `^/(\S*)$`. Estado `query` e `open` no `ChatInput`; a lista de skills é buscada uma vez na primeira abertura (`skillApi.list`) e guardada no componente. Filtro por `name.toLowerCase().includes(query)`. Teclado tratado em `onKeyDown` antes do envio: com a paleta aberta, ↑/↓ movem, Enter/Tab escolhem, Esc fecha; eventos durante composição de IME (`isComposing`) são ignorados. Ao escolher, o textarea é limpo da parte `/filtro` e a skill vira chip acima do campo (reaproveita o espaço do preview de imagem). A paleta é um `Popper`/`Paper` ancorado acima do campo, sem `Autocomplete` (que tomaria o foco do textarea).
8. **Envio.** `onSend(texto, imagem, skills)` e `chatApi.stream` leva `skillIds` no `forwardedProps` do AG-UI. Texto continua obrigatório. Os chips são limpos após o envio.
9. **Exibição.** `MessageBubble` mostra um chip `skill: nome` por item de `message.skills` na bolha do usuário; o chip da mensagem recém-enviada vem do evento `user_message_stored` (já carrega `skills`).
10. **Skill importada.** O selo aparece na paleta e no chip. Não há confirmação bloqueante no chat: o aviso reforçado continua sendo o do salvamento do agente. Ver Open Questions.

## Risks / Trade-offs

- [Skill grande consome tokens do turno] → limite de 3 skills por turno; sem limite de tamanho por skill (como já ocorre ao anexar), documentado.
- [Skill importada instrui um agente com filesystem/MCP externo, sem o aviso do agente] → selo visível na paleta e no chip; o risco é o mesmo de qualquer skill importada anexada.
- [Corpo do AG-UI com `forwardedProps` malformado] → ignorar o que não for `skillIds` como lista de GUID; valores inválidos viram 400 antes do stream.
- [Enter capturado pela paleta atrapalha quem digita `/` como texto normal] → quando nenhuma skill corresponde, a paleta mostra "Nenhuma skill encontrada" e Enter envia normalmente.

## Migration Plan

Uma migration EF Core adiciona `messages.UsedSkillNames text[] NOT NULL DEFAULT '{}'`; linhas existentes ficam com lista vazia. Reversão: reverter a migration (só perde os nomes gravados).

## Open Questions

- Pedir confirmação no chat quando uma skill importada for aplicada a um agente com filesystem ou MCP externo? A sessão precisaria expor as ferramentas do agente ao `ChatWindow`. Proposta: deixar para depois, se o selo se mostrar insuficiente.
