## 1. Validação com os modelos locais

- [x] 1.1 Criar o grupo `generative-ui` com `show_cards` e `show_table` mínimos (sem normalização completa) e anexá-lo a um agente de teste num ambiente isolado
- [x] 1.2 Escrever um script de medição (fora do repo, no scratchpad) que chama `/chat/agui` N vezes por modelo e por prompt (lista de hotéis, comparativo em tabela, pergunta sem UI) e mede tool chamada, argumentos válidos e chamada indevida
- [x] 1.3 Rodar a medição (com `llama3.2:3b`: `qwen3-vl:8b` e `gemma4:12b` travaram a máquina; ver design), registrar os resultados na seção de resultados do `design.md` e decidir o modelo recomendado; parar e reportar se a taxa de acerto for inaceitável

## 2. Backend: tools de UI

- [x] 2.1 Implementar `GenerativeUiToolProvider` (`Key="generative-ui"`) com `show_cards` e `show_table`, limites (12 itens, 10 colunas, 50 linhas), normalização, regra `https` e mensagem de erro corrigível sem lançar exceção
- [x] 2.2 Registrar o provider no DI e adicionar "Interface gerada" ao seed de `McpServerService`, e verificar que aparece como built-in e que `Update`/`Delete` são rejeitados
- [x] 2.3 Verificar por `curl` em `/chat/agui` que um agente com o grupo recebe as tools, e que o `TOOL_CALL_RESULT` traz o JSON normalizado (itens acima do limite, URL `javascript:`, lista vazia)

## 3. Frontend: registry e componentes

- [x] 3.1 Adicionar `zod`, os schemas de `card_list` e `table` e o registry em `components/chat/generative/`
- [x] 3.2 Implementar `CardList` (MUI Card: título, descrição, imagem, botão de link) com as regras de link e imagem e verificar com HTML malicioso no título e `javascript:` no link
- [x] 3.3 Implementar `DataTable` (MUI Table) com truncamento e rolagem horizontal
- [x] 3.4 Fazer o `ChatWindow` trocar o `ToolActivity` pelo componente quando o resultado for JSON válido de tipo registrado, com fallback para `ToolActivity` mostrando o motivo da falha

## 4. Ciclo de vida

- [x] 4.1 Manter as partes de UI do turno em `uiByMessageId` após `assistant_message_stored`, exibidas junto à mensagem do assistente enquanto a conversa estiver aberta, e limpar ao trocar de sessão
- [x] 4.2 Verificar que reabrir a conversa mostra só texto

## 5. Verificação no navegador e documentação

- [x] 5.1 Criar no navegador um agente com o grupo "Interface gerada" e verificar cards, tabela, fallback (JSON inválido provocado) e o erro corrigível
- [x] 5.2 Atualizar `spec.md` e `CLAUDE.md` (catálogo de tipos, como adicionar um tipo, limites desta etapa) e rodar `npm run build`
