## Context

Estado atual, lido em `ChatWindow.tsx`, `MessageBubble.tsx` e `generative/CardList.tsx`:

- **Rolagem:** um `useEffect` em `[messages, parts]` chama `bottomRef.scrollIntoView({ behavior: "smooth" })` incondicionalmente, a cada token. O contêiner rolável é um `Box` interno sem ref; o usuário nunca consegue sair do fim durante o streaming.
- **Turno ao vivo:** `parts` guarda a sequência ordenada (`text`/`tool`). O texto ao vivo usa `Typography` com `whiteSpace: "pre-wrap"` dentro de um `Paper` com avatar; os cards ao vivo ficam soltos, sem avatar e com largura própria (`maxWidth: 760`).
- **Turno persistido:** no `onDone` só as `ToolPart` com UI renderizável são guardadas em `uiByMessageId` (memória) e renderizadas **sempre acima** do `MessageBubble`, que usa `ReactMarkdown`. Ou seja, ao terminar o streaming a ordem muda, o texto passa de `pre-wrap` para markdown e o layout "pula".
- `MessageBubble` tem overrides de markdown só para código, `p`, `ul`, `ol`, `strong` e `a`; tabelas e títulos ficam sem estilo.

Ver `proposal.md` para a motivação. Não há projeto de testes de frontend; a verificação é por `npm run build` e pelo navegador contra a stack real.

## Goals / Non-Goals

**Goals:**
- Streaming que não prende a rolagem do usuário.
- Um componente de "turno do assistente" que renderiza ao vivo e depois de persistido da mesma forma e na mesma ordem.
- Markdown idêntico nos dois estados, com tabelas e títulos estilizados.

**Non-Goals:**
- Persistir a UI gerada no histórico (continua em memória).
- Virtualizar a lista, mudar tema ou cores, alterar o contrato das tools ou o backend.
- Restaurar o histórico antigo com a ordem real: o que veio do banco só tem texto.

## Decisions

1. **Acompanhar o fim só quando o usuário está perto dele.** Um ref `stickRef` guarda se a posição está a menos de 80 px do fim, atualizado no `onScroll` do contêiner. Um efeito de layout após cada mudança de conteúdo só rola se `stickRef` for verdadeiro. O contêiner ganha um ref próprio (hoje não tem). Alternativas descartadas: `IntersectionObserver` num sentinela (mais complexo para o mesmo resultado) e uma biblioteca de stick-to-bottom (nova dependência por um comportamento pequeno).
2. **Posicionamento imediato, sem `smooth`.** Durante o streaming o ajuste é `scrollTop = scrollHeight` (sem animação), porque a animação por token disputa a posição com o gesto do usuário. Animação suave fica apenas para o clique em "Ir para o fim".
3. **Conteúdo que cresce sem token.** Imagens dos cards e tabelas mudam a altura depois da renderização. Um `ResizeObserver` no wrapper do conteúdo reaplica o acompanhamento se `stickRef` for verdadeiro; fora do limiar ele não faz nada. O `overflow-anchor` do navegador não substitui isso, porque queremos o fim, não a âncora.
4. **Botão "Ir para o fim".** Estado booleano `showJump` derivado do `onScroll` (só atualiza quando o valor muda, para não renderizar a cada pixel), posicionado sobre o contêiner acima do input, sem ocupar espaço no fluxo. Clicar rola com `smooth`, marca `stickRef` e esconde o botão.
5. **Enviar mensagem e trocar de sessão forçam o fim.** `handleSend` marca `stickRef = true` e rola; o efeito de troca de sessão faz o mesmo depois de carregar o histórico.
6. **Um componente `AssistantTurn`.** Avatar na esquerda uma única vez, coluna de conteúdo à direita com `maxWidth` único (o do card, 760 px, limitado a 100% da largura disponível) e `gap` único entre blocos. Dentro dela, em ordem: bloco de texto (balão com markdown), `GenerativeUi` e `ToolActivity`. O balão deixa de ter `maxWidth: 75%` próprio e passa a usar a largura da coluna (`width: fit-content` para respostas curtas não esticarem). Usado para o turno ao vivo e para o persistido, de modo que não há duas implementações para divergirem.
7. **Ordem preservada também depois do fim do turno.** Hoje só as `ToolPart` de UI são guardadas. Passa-se a guardar a lista ordenada completa do turno (`text` e `tool`) por id da mensagem (`turnByMessageId`), apenas quando o turno teve UI renderizável. Se existir, o turno persistido é desenhado a partir dela (texto na posição certa); se não existir (histórico do banco, ou turno sem UI), usa-se o `MessageBubble` normal, com o texto persistido. Alternativa descartada: guardar a posição (offset de caractere) de cada UI e cortar o texto persistido, que depende de como os segmentos de texto são concatenados no servidor e quebraria com qualquer diferença de espaços.
8. **Markdown compartilhado.** Extrai-se um `AssistantMarkdown` (`ReactMarkdown` + `remark-gfm` + overrides) usado pelo `MessageBubble` e pelo texto ao vivo. Passa a cobrir `table` (dentro de um contêiner com `overflowX: auto`), `th`/`td`, `h1`–`h4`, `blockquote` e `hr`, com tamanhos e margens em torno do `body2` já usado. Markdown incompleto durante o streaming é tolerado pelo `react-markdown` (a árvore é reconstruída a cada atualização). O componente é memorizado por texto para não reprocessar blocos que não mudaram.
9. **Largura das UIs geradas.** `CardList` e `DataTable` deixam de definir largura máxima própria e preenchem a coluna do turno; o grid dos cards já se adapta (`auto-fill`).
10. **Verificação sem backend novo.** A rolagem é testada no navegador com um stream real e longo (modelo leve, uma chamada por vez), medindo `scrollTop` antes e depois dos tokens; o layout é conferido por screenshots dos três cenários (texto, cards+texto, tabela markdown), ao vivo e depois de terminado.

## Risks / Trade-offs

- [O limiar de 80 px parece "pegajoso" ou solto demais] → valor único e fácil de ajustar; testar com uma mensagem longa.
- [`ResizeObserver` e o efeito de rolagem entram em laço] → só ajustam `scrollTop` quando `stickRef` é verdadeiro e a posição ainda não está no fim.
- [Reprocessar markdown a cada token] → memorizar por texto; respostas de chat são curtas e o custo é aceitável. Se pesar, atrasar a atualização com `requestAnimationFrame`, sem mudar o contrato.
- [Dois caminhos para o turno persistido (com e sem `turnByMessageId`)] → ambos usam `AssistantTurn`; só muda a fonte da lista de partes.
- [Quem recarrega a página perde cards, como hoje] → comportamento herdado e declarado como fora de escopo.
- [Mudança de largura do balão de 75% para a coluna] → respostas curtas continuam curtas por `fit-content`; conferir em tela larga e estreita.

## Migration Plan

Apenas frontend: `npm run build` e redeploy do container `frontend`. Sem banco, sem API, sem variáveis. Reversão: voltar o commit; nada persistido muda.

## Resultados da verificação

Stack real (frontend reconstruído, `llama3.2:3b`, uma chamada por vez) e, para o que depende de tempo de streaming, um stream AG-UI sintético injetado no navegador (o modelo local às vezes entrega a resposta de uma vez, o que não exercita a rolagem durante a geração).

- **Rolagem durante o streaming (stream sintético, ~12 s):** depois de subir 300 px, o `scrollTop` ficou constante enquanto a altura cresceu de 7810 para 8454 px, e o botão "Ir para o fim" ficou visível. Voltando ao fim, a distância do fim ficou em no máximo 1 px durante todo o streaming seguinte.
- **Altura que muda sem token:** com o usuário no fim, aumentar um card em 400 px manteve a distância em 0; com o usuário acima, o `scrollTop` não mudou.
- **Enviar depois de subir** volta ao fim e acompanha; **abrir uma sessão** posiciona no fim.
- **Ordem e layout:** "introdução → cards → comentário com tabela, título e citação" fica em um avatar e uma coluna, igual ao vivo e depois de persistido; na stack real, uma busca de hotéis mostrou 6 cards e o texto do modelo na mesma coluna. Tabela gerada (`table`) e tabela markdown rolam na horizontal dentro do bloco; a página não ganha rolagem horizontal. Sem erros novos no console.
- **Ajuste durante a verificação:** o desenho inicial (só `onScroll` atualizando `followRef`) perdia a corrida contra um token que chegava antes do evento de scroll e puxava o usuário de volta ao fim. Foi adicionado `lastAutoTopRef` (a posição para onde o próprio chat rolou por último; o conteúdo só cresce, então estar acima dela significa que o usuário subiu), que independe da ordem dos eventos.
- **Desvio do desenho:** o `MessageBubble` agora delega as mensagens do assistente ao `AssistantTurn` (com um único trecho de texto), em vez de manter um balão próprio. Assim o histórico vindo do banco e o turno ao vivo têm a mesma largura e o mesmo avatar.
- **Achado fora de escopo:** o app não é responsivo abaixo de cerca de 700 px (a barra lateral fixa deixa uma coluna de chat muito estreita); não foi alterado aqui.
