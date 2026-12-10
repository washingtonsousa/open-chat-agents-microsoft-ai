# Spec Delta

## Purpose

Define como uma resposta do assistente (texto, cards, tabelas e atividade de tools) é composta visualmente, para que o conteúdo gerado e o texto pareçam um único bloco coerente, igual durante o streaming e depois dele.

## ADDED Requirements

### Requirement: One visual block per assistant turn
Todo o conteúdo de uma resposta do assistente (texto, cards, tabelas e atividade de tools) SHALL ser exibido dentro de um único bloco, com o avatar do assistente exibido uma única vez e todos os elementos alinhados na mesma coluna e com a mesma largura máxima.

#### Scenario: Resposta com cards e texto
- **WHEN** o assistente responde com uma lista de cards e um texto
- **THEN** cards e texto aparecem sob um único avatar, alinhados à mesma borda esquerda e limitados à mesma largura

#### Scenario: Resposta só com texto
- **WHEN** o assistente responde apenas com texto
- **THEN** a aparência é a mesma de antes desta mudança, sem espaço extra

### Requirement: Content follows the order of the turn
A UI gerada (cards e tabelas) SHALL ser exibida na posição em que a tool foi chamada durante a resposta em relação ao texto, e não sempre acima ou abaixo do texto.

#### Scenario: Texto, depois cards
- **WHEN** o modelo escreve uma introdução e depois chama uma tool que gera cards
- **THEN** a introdução aparece acima dos cards

#### Scenario: Cards, depois texto
- **WHEN** a tool gera cards antes de qualquer texto e o modelo comenta depois
- **THEN** os cards aparecem acima do comentário

### Requirement: Consistent spacing between blocks
O espaçamento vertical entre os elementos do bloco (texto, cards, tabelas, atividade de tools) SHALL ser uniforme e definido por um único padrão, sem folgas ou colamentos diferentes conforme a combinação de elementos.

#### Scenario: Combinações diferentes
- **WHEN** a resposta combina texto, cards e tabela em ordens diferentes
- **THEN** a distância entre elementos consecutivos é a mesma em todas as combinações

### Requirement: Same text rendering while streaming and after
O texto do assistente SHALL ser renderizado com o mesmo formato (markdown) durante o streaming e depois que a resposta termina, de modo que o término do streaming não altere largura, quebras de linha nem espaçamento do texto já exibido.

#### Scenario: Fim do streaming
- **WHEN** a resposta termina e a mensagem passa de "em geração" para persistida
- **THEN** o texto não muda de aparência nem de posição

#### Scenario: Markdown incompleto durante a geração
- **WHEN** o texto parcial contém markdown ainda não fechado (por exemplo, uma lista ou negrito pela metade)
- **THEN** o texto é exibido sem quebrar o layout nem lançar erro

### Requirement: Complete markdown styling
O balão do assistente SHALL estilizar de forma coerente com o tema tabelas (com cabeçalho, bordas leves e rolagem horizontal quando largas), títulos, citações e linhas horizontais, além dos elementos já estilizados (parágrafos, listas, código, negrito e links).

#### Scenario: Tabela em markdown
- **WHEN** a resposta contém uma tabela em markdown
- **THEN** a tabela é exibida com cabeçalho distinto e bordas, e rola horizontalmente se for mais larga que o bloco

#### Scenario: Títulos
- **WHEN** a resposta contém títulos em markdown
- **THEN** os títulos têm hierarquia visual legível e margens consistentes com o restante do texto

### Requirement: Generated UI width within the turn
Cards e tabelas gerados SHALL respeitar a largura do bloco do turno e SHALL NOT ultrapassá-la em telas estreitas.

#### Scenario: Tela estreita
- **WHEN** a janela é estreita
- **THEN** cards e tabelas cabem na largura do bloco, com rolagem horizontal da tabela se necessário
