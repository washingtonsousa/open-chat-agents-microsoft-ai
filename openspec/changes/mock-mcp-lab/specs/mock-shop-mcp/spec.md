# Spec Delta

## Purpose

Fornecer um servidor MCP de mock com um catálogo de e-commerce semeado (categorias variadas, preço, estoque, avaliação e imagens) para experimentar jornadas de descoberta e recomendação de produtos por um agente.

## ADDED Requirements

### Requirement: Seeded product catalog
O servidor MCP de produtos SHALL manter um catálogo semeado de forma idempotente na partida, com pelo menos 36 produtos em pelo menos 6 categorias, cada um com `id` (texto estável), nome, marca, categoria, descrição curta, preço numérico em BRL, preço anterior opcional, quantidade em estoque, avaliação média (0 a 5), número de avaliações, atributos livres (pares rótulo e valor) e uma chave de imagem.

#### Scenario: Primeira partida
- **WHEN** o serviço inicia sem banco existente
- **THEN** o catálogo é criado com os produtos do seed e as chaves de imagem referenciam arquivos existentes

#### Scenario: Partida repetida
- **WHEN** o serviço reinicia com o banco já populado
- **THEN** o catálogo não é duplicado nem alterado

### Requirement: Stateless MCP over HTTP
O servidor SHALL expor suas tools por MCP sobre HTTP em uma única rota, sem exigir estado de sessão entre chamadas.

#### Scenario: Nova conexão a cada turno
- **WHEN** a plataforma conecta de novo e chama uma tool
- **THEN** a tool responde normalmente, sem depender de chamadas anteriores

### Requirement: search_products with filters
A tool `search_products` SHALL aceitar filtros opcionais por texto livre (nome, marca ou descrição), categoria, preço mínimo, preço máximo e `limit`, todos escalares com valor padrão, e SHALL devolver `type: "product_list"` com no máximo `limit` itens (teto fixo de 12). A ordenação padrão SHALL ser por relevância do texto quando houver texto e por avaliação decrescente nos demais casos.

#### Scenario: Busca por texto e faixa de preço
- **WHEN** a tool é chamada com texto "fone" e preço máximo 300
- **THEN** o resultado contém só produtos que casam com "fone" e custam até 300

#### Scenario: Categoria inexistente
- **WHEN** a categoria informada não existe
- **THEN** a tool devolve texto listando as categorias disponíveis

#### Scenario: Nenhum resultado
- **WHEN** nenhum produto atende aos filtros
- **THEN** a tool devolve texto sugerindo relaxar os filtros, e não uma lista vazia

#### Scenario: Limite acima do teto
- **WHEN** `limit` é maior que o teto
- **THEN** o resultado respeita o teto

### Requirement: Numeric and tolerant arguments
Os parâmetros das tools SHALL aceitar números enviados como texto e SHALL tratar texto não numérico como ausente, sem lançar exceção; ids são sempre texto.

#### Scenario: Preço como texto
- **WHEN** `max_price` chega como "300"
- **THEN** o filtro é aplicado como número

#### Scenario: Valor inválido
- **WHEN** `max_price` chega como "barato"
- **THEN** o filtro é ignorado e a busca segue

### Requirement: get_product returns full details
A tool `get_product` SHALL receber o `id` e devolver `type: "product_list"` com um único item contendo todos os campos, inclusive os atributos; para `id` inexistente SHALL devolver texto `Erro: ...` sugerindo `search_products`.

#### Scenario: Id existente
- **WHEN** `get_product` é chamada com um id válido
- **THEN** o resultado traz o produto com todos os atributos

#### Scenario: Id inexistente
- **WHEN** o id não existe
- **THEN** a tool devolve texto `Erro: ...` orientando a usar `search_products`

### Requirement: check_stock
A tool `check_stock` SHALL receber o `id` e devolver dados simples (id, nome, quantidade em estoque e se há disponibilidade) como texto JSON, sem `type` de UI, para o modelo responder com precisão; id inexistente SHALL resultar em texto `Erro: ...`.

#### Scenario: Produto com estoque
- **WHEN** o produto tem quantidade maior que zero
- **THEN** o resultado informa a quantidade e disponibilidade verdadeira

#### Scenario: Produto esgotado
- **WHEN** o produto tem quantidade zero
- **THEN** o resultado informa disponibilidade falsa

### Requirement: Domain data only
Os resultados das tools SHALL conter apenas dados de domínio (preço numérico, campos tipados e chave de imagem) e SHALL NOT conter HTML, URLs de imagens externas nem descrição de layout.

#### Scenario: Resultado de busca
- **WHEN** qualquer tool de produtos devolve um resultado estruturado
- **THEN** a imagem é uma chave de ativo e o preço é um número, sem texto de formatação
