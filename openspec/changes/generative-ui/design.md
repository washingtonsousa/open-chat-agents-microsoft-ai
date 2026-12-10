## Context

`agui-chat-stream` entrega `TOOL_CALL_START/ARGS/END/RESULT` ao frontend e um `ToolActivity` genérico. Tools nativas já seguem o padrão `IBuiltInToolProvider` (ex.: `DateTimeToolProvider`) e aparecem como um `McpServer` com `Kind=BuiltIn`. O resultado de uma tool nativa chega no stream como o JSON retornado pela função, então uma tool que devolve um objeto estruturado já é transportada sem mudar o protocolo. O `ChatWindow` hoje descarta as partes do turno quando o `assistant_message_stored` chega.

## Goals / Non-Goals

**Goals:**
- O modelo escolhe um componente chamando uma tool; o servidor valida; o cliente valida de novo e renderiza.
- Falha de validação nunca derruba a tela e dá ao modelo a chance de corrigir.
- Medir, antes de investir na UI, se os modelos locais chamam as tools com confiabilidade.

**Non-Goals:**
- Persistir UI no histórico (segunda etapa).
- Interatividade que volte ao modelo (botões que enviam mensagem, formulários). Nesta etapa só links.
- Iframe/HTML gerado pelo modelo, ou qualquer código vindo do modelo.

## Decisions

1. **Tool de UI = tool de dados.** `show_cards`/`show_table` não "desenham" nada no servidor: validam, normalizam e devolvem JSON (`{ "type": "card_list", ... }`). O componente fica 100% no frontend. Alternativa descartada: blocos de código especiais no texto, que dependem de o modelo fechar o markdown certo e não têm validação por schema.
2. **Mesmo padrão dos built-ins.** Novo `GenerativeUiToolProvider` (`Key="generative-ui"`), sem dependências de DI (Singleton, como `DateTimeToolProvider`), semeado em `McpServerService.BuiltInServers`. Alternativa descartada: ligar as tools de UI em todo agente sempre, pois modelos pequenos se perdem com muitas tools; fica opt-in por agente.
3. **Servidor normaliza em vez de rejeitar.** Excesso de itens é cortado, células são ajustadas, URLs não `https` são descartadas e contadas. Só erro estrutural (lista vazia, `title` ausente) vira mensagem de texto de erro. Assim modelos pequenos acertam mais vezes e a tela quase nunca cai no fallback.
4. **Reconhecer UI pelo conteúdo, não pelo nome da tool.** O frontend faz `JSON.parse` do resultado e olha `type`. Qualquer tool (inclusive MCP externo no futuro) que devolver um `type` registrado e válido é renderizada. Resultado não JSON, JSON sem `type` conhecido ou schema inválido → `ToolActivity`.
5. **Zod no cliente** com um schema por tipo, em um arquivo único (`generative/schemas.ts`); o registry exporta `{ schema, Component }` por tipo. Adicionar um tipo novo é uma entrada no registry + schema + componente + tool no servidor.
6. **Ciclo de vida das partes.** Hoje `onDone` zera as partes. Passa a mover as partes de UI do turno para um mapa em memória `uiByMessageId` (chave: id da mensagem do assistente que chegou em `assistant_message_stored`), mantido enquanto a conversa estiver aberta; só texto e atividade comum são descartados. Trocar de sessão ou recarregar limpa o mapa (limite desta etapa).
7. **Segurança.** Texto sempre como nó de texto React (sem `dangerouslySetInnerHTML`). Link: `new URL()` + `protocol === "https:"`, senão sem link. Imagem: mesma regra, `referrerPolicy="no-referrer"`, `loading="lazy"`, esconde em `onError`. O servidor aplica a mesma regra (defesa em profundidade); o cliente não confia nele.
8. **Validação com modelos antes da UI.** Um script de medição chama `/chat/agui` N vezes por modelo com 3 prompts (lista de hotéis, comparativo em tabela, pergunta sem UI) e conta: tool chamada, argumentos válidos, tool chamada sem necessidade. O resultado vai para este design (seção de resultados) e decide se o modelo recomendado muda e se a descrição das tools precisa de exemplos. Se a taxa de acerto for inaceitável, parar e reportar antes de construir os componentes.

## Risks / Trade-offs

- [Modelos pequenos chamam a tool errada ou com JSON ruim] → normalização no servidor, mensagem de erro corrigível, fallback no cliente, medição prévia.
- [Modelo repete a lista em texto depois de mostrar os cards] → instrução curta na descrição das tools ("não repita o conteúdo em texto") e medição do efeito.
- [UI some ao recarregar] → aceito nesta etapa, documentado; a persistência exige guardar partes da mensagem no banco.
- [Imagens `https` de terceiros vazam o IP do usuário] → `no-referrer`; aceitável para o ambiente atual, anotado como ponto de atenção.

## Open Questions

- Os cards precisam de botão com ação além de link (ex.: "perguntar mais sobre este hotel")? Fica para uma etapa de interatividade.

## Resultados da medição com modelos locais

Executada via `/chat/agui` num ambiente isolado, 3 prompts (lista de hotéis, tabela de planos, pergunta factual sem UI), N=5 por prompt, uma chamada por vez.

**Desvio do plano:** `qwen3-vl:8b` e `gemma4:12b` travaram a máquina de desenvolvimento (o único dado do qwen3-vl: ~3 min por chamada e a tool chamada em 1 de 5 no prompt de cards; o gemma4:12b não chegou a ser medido). Por decisão do usuário, a medição passou a usar um modelo leve com suporte a tools, `llama3.2:3b` (2 GB, sem "thinking"). `gemma3:4b` e `llama3` instalados não aceitam tools no Ollama.

**Achados com `llama3.2:3b`:**
1. **Modelos pequenos mandam listas como texto JSON** (`"items": "[{...}]"`, até `link` como texto dentro do texto). Com parâmetros tipados, o framework lançava exceção e o modelo só via `Error: Function failed.`; **0 de 3 chamadas válidas**. Corrigido: as tools aceitam array ou texto JSON de array em `items`, `columns`, `rows` e `link` (e `link` só com a URL). Depois disso, **toda chamada real gerou resultado válido**.
2. **Chamada indevida:** na pergunta factual o modelo chamou `show_cards` em 5 de 5 (um card para "Tóquio", com URLs de imagem/link inventadas). Descrição das tools reforçada ("use só quando o usuário pedir várias opções", "nunca invente URLs") derrubou para 1 de 5.
3. **Taxa de chamada quando pedida:** cards 3/5; tabela entre 2/6 e 4/5 em repetições. Nos demais casos o modelo responde só em texto (a resposta continua útil) ou escreve a chamada como texto.
4. **Repete o conteúdo em texto** depois de mostrar a UI, apesar da instrução de não repetir.

**Decisão:** seguir com a UI. O fallback para texto/cartão cobre o modelo que não chama a tool, a normalização cobre argumentos mal formados, e o recomendado para uso confiável continua sendo um modelo maior com tool calling nativo. Ponto de atenção: modelos pequenos inventam URLs de imagem e link; o cliente esconde imagem que falha e só abre `https`, mas um link inventado pode apontar para uma página inexistente.
