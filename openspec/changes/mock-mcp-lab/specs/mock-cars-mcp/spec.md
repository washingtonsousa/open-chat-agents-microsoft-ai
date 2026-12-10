# Spec Delta

## Purpose

Fornecer um servidor MCP de mock com um catálogo de carros semeado (preço, opcionais, imagens) para experimentar jornadas de busca, comparação e financiamento por um agente, sem depender de serviços externos.

## ADDED Requirements

### Requirement: Seeded car catalog
O servidor MCP de carros SHALL manter um catálogo semeado de forma idempotente na partida, com pelo menos 20 veículos de pelo menos 6 marcas, cada um com `id` (texto estável), marca, modelo, versão, ano, quilometragem, combustível, câmbio, carroceria, cor, preço numérico em BRL, lista de opcionais e uma chave de imagem.

#### Scenario: Primeira partida
- **WHEN** o serviço inicia sem banco existente
- **THEN** o catálogo é criado com os veículos do seed e as chaves de imagem referenciam arquivos existentes

#### Scenario: Partida repetida
- **WHEN** o serviço reinicia com o banco já populado
- **THEN** o catálogo não é duplicado nem alterado

### Requirement: Stateless MCP over HTTP
O servidor SHALL expor suas tools por MCP sobre HTTP em uma única rota, sem exigir estado de sessão entre chamadas, de modo que uma nova conexão a cada turno do chat funcione sem perda de contexto.

#### Scenario: Nova conexão a cada turno
- **WHEN** a plataforma conecta de novo e chama uma tool
- **THEN** a tool responde normalmente, sem depender de chamadas anteriores

### Requirement: search_cars with filters
A tool `search_cars` SHALL aceitar filtros opcionais por marca, modelo, carroceria, combustível, ano mínimo, preço máximo e `limit`, todos escalares com valor padrão, e SHALL devolver um resultado `type: "vehicle_list"` com no máximo `limit` itens (teto fixo de 12), ordenados por preço crescente.

#### Scenario: Busca por marca e preço
- **WHEN** a tool é chamada com marca "Toyota" e preço máximo 150000
- **THEN** o resultado contém só veículos Toyota com preço até 150000, em ordem crescente de preço

#### Scenario: Sem filtros
- **WHEN** a tool é chamada sem argumentos
- **THEN** devolve até o limite padrão de veículos, sem erro

#### Scenario: Limite acima do teto
- **WHEN** `limit` é maior que o teto
- **THEN** o resultado respeita o teto

#### Scenario: Nenhum resultado
- **WHEN** nenhum veículo atende aos filtros
- **THEN** a tool devolve texto explicando que nada foi encontrado e sugerindo relaxar os filtros, e não uma lista vazia

### Requirement: Numeric and tolerant arguments
Os parâmetros das tools SHALL aceitar números enviados como texto (por exemplo "150000" ou "150.000") e SHALL tratar texto não numérico como ausente, sem lançar exceção; ids são sempre texto.

#### Scenario: Preço máximo como texto
- **WHEN** `max_price` chega como "150000"
- **THEN** o filtro é aplicado como número

#### Scenario: Valor inválido
- **WHEN** `max_price` chega como "barato"
- **THEN** o filtro é ignorado e a busca segue

### Requirement: get_car returns full details
A tool `get_car` SHALL receber o `id` e devolver `type: "vehicle_list"` com um único item contendo todos os campos do veículo, inclusive a lista completa de opcionais; para `id` inexistente SHALL devolver um texto de erro que sugere usar `search_cars`.

#### Scenario: Id existente
- **WHEN** `get_car` é chamada com um id válido
- **THEN** o resultado traz o veículo com todos os opcionais

#### Scenario: Id inexistente
- **WHEN** o id não existe
- **THEN** a tool devolve texto `Erro: ...` orientando a buscar com `search_cars`

### Requirement: compare_cars
A tool `compare_cars` SHALL receber de 2 a 4 ids (texto separado por vírgulas) e devolver um `type: "table"` com uma coluna por veículo e uma linha por atributo (preço, ano, quilometragem, combustível, câmbio, carroceria e quantidade de opcionais).

#### Scenario: Comparação válida
- **WHEN** a tool recebe três ids existentes
- **THEN** a tabela tem uma coluna de atributo e três colunas de veículos

#### Scenario: Quantidade fora do intervalo
- **WHEN** recebe um único id ou mais de quatro
- **THEN** devolve texto `Erro: ...` informando o intervalo permitido

### Requirement: simulate_financing
A tool `simulate_financing` SHALL receber o id do veículo, o valor de entrada e o número de parcelas e devolver `type: "financing_simulation"` com preço, entrada, valor financiado, parcelas, taxa mensal aplicada, valor da parcela e total pago, calculados de forma determinística (tabela Price) a partir de uma taxa mensal fixa do mock; entrada maior ou igual ao preço, entrada negativa ou parcelas fora de 6 a 72 SHALL resultar em texto `Erro: ...`.

#### Scenario: Simulação válida
- **WHEN** a tool é chamada com um id válido, entrada de 20000 e 48 parcelas
- **THEN** o resultado traz valor financiado = preço − entrada, parcela e total coerentes com a taxa, sempre os mesmos para a mesma entrada

#### Scenario: Entrada inválida
- **WHEN** a entrada é igual ou maior que o preço
- **THEN** devolve texto `Erro: ...` explicando o problema

### Requirement: Domain data only
Os resultados das tools SHALL conter apenas dados de domínio (preço numérico, campos tipados e chave de imagem) e SHALL NOT conter HTML, URLs de imagens externas nem descrição de layout.

#### Scenario: Resultado de busca
- **WHEN** qualquer tool de carros devolve um resultado estruturado
- **THEN** a imagem é uma chave de ativo e o preço é um número, sem texto de formatação
