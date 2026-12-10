## 1. Backend: contrato, validação e persistência

- [x] 1.1 Adicionar `UsedSkillNames` (`string[]`) à entidade `Message`, configurar a coluna `text[]` não nula com padrão vazio no `AppDbContext`, gerar a migration e verificar que `dotnet ef migrations has-pending-model-changes` não aponta mudanças
- [x] 1.2 Estender `IMessageRepository.CreateAsync` e `MessageResponse` com `Skills` (sempre presente) e verificar que o histórico de mensagens antigas devolve `skills: []`
- [x] 1.3 Implementar `SkillService.ResolveForTurnAsync(ids)` (deduplica, máximo 3, id inexistente → erro) e verificar os cenários de skill inexistente, mais de 3 e duplicados
- [x] 1.4 Aceitar `skill_ids` em `ChatRequest` e `forwardedProps.skillIds` em `/chat/agui`, resolver antes de abrir o SSE e verificar por `curl` que id inválido responde erro sem criar mensagem nem emitir eventos

## 2. Backend: injeção no turno

- [x] 2.1 Em `ChatService`, inserir cada skill como mensagem de sistema do turno (sem duplicar skills já anexadas ao agente), gravar os nomes na mensagem do usuário e manter a moderação só sobre o texto digitado
- [x] 2.2 Verificar por `curl` nos dois endpoints que o turno com skill muda a resposta do modelo (skill com instrução inequívoca) e que o turno seguinte sem skill não a aplica
- [x] 2.3 Verificar que o texto gravado da mensagem não contém o conteúdo da skill e que o nome gravado sobrevive a renomear e a apagar a skill

## 3. Frontend: paleta

- [x] 3.1 Adicionar `skills` ao tipo `Message`, `skillIds` em `chatApi.stream` (`forwardedProps`) e `onSend(texto, imagem, skills)`, e verificar que `npm run build` passa
- [x] 3.2 Implementar a paleta no `ChatInput` (detecção `^/(\S*)$`, filtro, carregamento único das skills, estado vazio e de erro) e verificar no navegador que abre e fecha nos cenários da spec, inclusive que `/` no meio do texto não abre
- [x] 3.3 Implementar a navegação por teclado (↑/↓, Enter/Tab, Esc, ignorar IME) e verificar que Enter sem paleta continua enviando e que Enter na paleta escolhe sem enviar
- [x] 3.4 Implementar os chips (até 3, remover, desabilitar a já escolhida, selo "importada") e verificar o limite e a remoção no navegador

## 4. Frontend: histórico e verificação

- [x] 4.1 Mostrar o chip "skill: nome" na bolha do usuário e verificar ao vivo e depois de recarregar a conversa
- [x] 4.2 Verificar de ponta a ponta no navegador: `/` → escolher skill → enviar → resposta aplicando a skill → chip no histórico; e que a falha ao carregar skills não impede o envio normal

## 5. Documentação e integração

- [x] 5.1 Atualizar `spec.md` e `CLAUDE.md` (campo `skill_ids`/`forwardedProps.skillIds`, injeção por turno, `UsedSkillNames`, limites) e rodar `npm run build`
- [x] 5.2 Subir o stack com Docker Compose e verificar a invocação pelo chat e que o `/chat/stream` de um consumidor remoto segue funcionando, agora com o campo `skills`
