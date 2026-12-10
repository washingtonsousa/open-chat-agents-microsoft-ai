## Why

Dois problemas atrapalham o chat quando o agente responde com cards e tabelas. Enquanto o texto é gerado, a página rola para o fim a cada token e o usuário não consegue subir para ler o que já veio. E o bloco de texto que acompanha os cards ou a tabela fica desarmônico: largura e avatar diferentes, texto que "pula" ao terminar o streaming, tabelas em markdown sem estilo e a UI sempre acima do texto.

## What Changes

- **Rolagem inteligente:** o chat só acompanha o fim da conversa quando o usuário já está perto dele. Se ele rolar para cima durante o streaming, a rolagem automática para. Quando está afastado do fim aparece um botão "Ir para o fim"; enviar uma nova mensagem volta a acompanhar.
- **Turno do assistente harmônico:** cards, tabelas e texto de uma mesma resposta passam a ser um único bloco, com o avatar uma vez e a mesma coluna e largura, em vez de a UI ficar solta com largura própria e o texto num balão à parte.
- **Mesma renderização no streaming e no final:** o texto durante a geração usa o mesmo markdown do texto final, sem mudança de layout quando termina.
- **Markdown completo no balão:** tabelas, títulos, citações e linhas horizontais ganham estilo coerente com o tema.
- **Ordem preservada:** a UI gerada aparece na posição em que a tool foi chamada na resposta, e não sempre acima do texto.
- Fora de escopo: persistir a UI gerada no histórico (continua só em memória), virtualização da lista de mensagens, alterar cores ou o tema, mudar o contrato das tools.

## Capabilities

### New Capabilities
- `chat-autoscroll`: quando o chat acompanha o fim da conversa, quando para, e o botão para voltar ao fim.
- `chat-assistant-turn-layout`: a composição visual de uma resposta do assistente (texto, cards, tabelas e atividade de tools) e a renderização uniforme do texto.

### Modified Capabilities

## Impact

- Frontend: `ChatWindow.tsx` (rolagem e composição do turno), `MessageBubble.tsx` (markdown), `generative/CardList.tsx` e `DataTable.tsx` (largura e alinhamento dentro do turno), um componente de markdown compartilhado.
- Sem mudança de backend, banco ou contratos das tools.
