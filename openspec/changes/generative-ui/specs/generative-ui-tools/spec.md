## ADDED Requirements

### Requirement: Built-in generative UI tool group
O sistema SHALL oferecer um grupo de tools nativas com a chave `generative-ui`, exibido na lista de Servidores MCP com o selo "built-in" e anexável a agentes como os demais grupos embutidos, sem poder ser editado ou excluído.

#### Scenario: Grupo disponível no seed
- **WHEN** a API inicia
- **THEN** existe um servidor built-in "Interface gerada" com a chave `generative-ui`, criado de forma idempotente

#### Scenario: Agente com o grupo anexado
- **WHEN** um agente com o grupo anexado inicia um turno
- **THEN** as tools `show_cards` e `show_table` são oferecidas ao modelo

### Requirement: Card list tool
A tool `show_cards` SHALL receber um título opcional e uma lista de 1 a 12 itens, cada um com `title` (obrigatório), `description`, `image_url` e `link` (com `label` e `url`) opcionais, e SHALL devolver esse conteúdo normalizado como resultado da tool.

#### Scenario: Chamada válida
- **WHEN** o modelo chama `show_cards` com itens válidos
- **THEN** o resultado contém `type: "card_list"` e os itens normalizados

#### Scenario: Itens acima do limite
- **WHEN** o modelo envia mais de 12 itens
- **THEN** a tool devolve apenas os 12 primeiros e indica o corte no resultado

### Requirement: Table tool
A tool `show_table` SHALL receber um título opcional, de 1 a 10 colunas e até 50 linhas, e SHALL devolver `type: "table"` com os dados normalizados.

#### Scenario: Linha com número de células diferente das colunas
- **WHEN** uma linha tem mais ou menos células que colunas
- **THEN** a linha é ajustada (truncada ou completada com vazio) e a tool não falha

### Requirement: URL validation on the server
O servidor SHALL aceitar somente URLs `https` absolutas em `image_url` e `link.url`; qualquer outra SHALL ser descartada do item, e o resultado SHALL indicar quantos campos foram descartados.

#### Scenario: Link com esquema perigoso
- **WHEN** um item traz `link.url` com `javascript:` ou `http:`
- **THEN** o item é mantido sem o link e o resultado registra o descarte

### Requirement: Invalid arguments return a correctable error
Quando os argumentos não puderem ser normalizados (por exemplo, lista vazia ou item sem `title`), a tool SHALL devolver uma mensagem de erro em texto descrevendo o problema, para que o modelo possa tentar de novo, e SHALL NOT lançar exceção.

#### Scenario: Lista vazia
- **WHEN** o modelo chama `show_cards` com `items` vazio
- **THEN** o resultado é uma mensagem de erro em texto e o turno continua
