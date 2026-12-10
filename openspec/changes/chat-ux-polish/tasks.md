# Tasks

## 1. Rolagem inteligente

- [x] 1.1 Dar ref ao contêiner rolável de `ChatWindow`, manter `stickRef` (distância do fim menor que 80 px, atualizada no `onScroll`) e trocar o `scrollIntoView` incondicional por um ajuste imediato que só roda quando `stickRef` é verdadeiro; verificar no navegador, com uma resposta longa em streaming, que ao rolar para cima o `scrollTop` não é alterado pelos novos tokens e que ao voltar ao fim o acompanhamento é retomado
- [x] 1.2 Reaplicar o acompanhamento quando a altura do conteúdo muda sem token (imagens dos cards, tabelas) com um `ResizeObserver`, só quando `stickRef` é verdadeiro; verificar com uma busca que gera cards com imagens que o fim continua visível depois que as imagens carregam e que, se o usuário tiver subido, nada se mexe
- [x] 1.3 Adicionar o botão "Ir para o fim" (visível só fora do limiar, sem ocupar espaço no fluxo, rolagem suave ao clicar e retomada do acompanhamento) e forçar o fim ao enviar mensagem e ao trocar de sessão; verificar no navegador os três comportamentos (aparece ao subir, leva ao fim e some, enviar depois de ler o histórico volta ao fim)

## 2. Turno do assistente harmônico

- [x] 2.1 Extrair `AssistantMarkdown` (`ReactMarkdown` + `remark-gfm`, memorizado por texto) com os overrides atuais mais tabela (contêiner com rolagem horizontal, cabeçalho e bordas leves), `th`/`td`, títulos `h1`–`h4`, citação e linha horizontal, e usá-lo no `MessageBubble`; verificar com `npm run build` e uma resposta que contém tabela, títulos e citação que tudo aparece estilizado
- [x] 2.2 Criar o componente `AssistantTurn` (avatar uma vez, coluna única com largura máxima e espaçamento padrão, partes em ordem: texto com `AssistantMarkdown`, `GenerativeUi`, `ToolActivity`) e usá-lo no turno ao vivo no lugar do `Typography` com `pre-wrap` e dos cards soltos; verificar que um turno com texto e cards mostra um único avatar e a mesma borda e largura para ambos, e que markdown incompleto durante o streaming não quebra o layout
- [x] 2.3 Guardar a lista ordenada do turno (`text` e `tool`) por id da mensagem quando houver UI renderizável (`turnByMessageId`, só em memória) e desenhar o turno persistido com `AssistantTurn` a partir dela, mantendo o `MessageBubble` para o histórico vindo do banco e para turnos sem UI; verificar que ao terminar o streaming o texto não muda de aparência nem de posição e que "introdução, cards, comentário" mantém essa ordem depois do fim
- [x] 2.4 Fazer `CardList` e `DataTable` preencherem a coluna do turno (remover a largura máxima própria) e conferir o espaçamento uniforme entre texto, cards, tabela e atividade; verificar com screenshots em janela larga e estreita que nada ultrapassa o bloco e que a tabela gerada rola na horizontal quando necessário

## 3. Verificação e documentação

- [x] 3.1 Verificar na stack real (um modelo leve, uma chamada por vez) os seis cenários: resposta só de texto igual a antes, texto longo com rolagem para cima durante o streaming, busca que gera cards, tabela em markdown, tabela gerada por `show_table` e troca de sessão; rodar `npm run build` sem erros e registrar no design os achados
- [x] 3.2 Atualizar `CLAUDE.md` (seção de generative UI: turno único via `AssistantTurn`, `turnByMessageId` só em memória e regra de acompanhar o fim) e `spec.md` (comportamento de rolagem e do turno), e verificar que as referências a arquivos e componentes existem
