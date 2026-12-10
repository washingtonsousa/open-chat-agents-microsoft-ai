# Spec Delta

## Purpose

Definir como o chat exibe resultados de tools que devolvem dados de domínio (veículos, produtos, simulação de financiamento): o frontend escolhe o componente pelo tipo do resultado e formata os dados, sem que a tool descreva layout.

## ADDED Requirements

### Requirement: Domain types in the closed registry
O frontend SHALL reconhecer os tipos `vehicle_list`, `product_list` e `financing_simulation` pelo conteúdo do resultado de uma tool (nunca pelo nome da tool), validar cada um contra um schema e exibir o componente correspondente; um resultado que não passe no schema SHALL cair no cartão genérico de atividade da tool, sem quebrar o chat.

#### Scenario: Lista de veículos válida
- **WHEN** uma tool devolve `type: "vehicle_list"` com itens válidos
- **THEN** o chat exibe um card por veículo

#### Scenario: Resultado inválido
- **WHEN** o resultado tem `type: "product_list"` mas um item sem nome ou com preço não numérico
- **THEN** o chat exibe o cartão genérico da tool e nenhum erro de renderização

#### Scenario: Tool com nome diferente
- **WHEN** outra tool, com outro nome, devolve `type: "vehicle_list"` válido
- **THEN** o chat exibe os cards de veículo do mesmo jeito

### Requirement: Open the MCP result envelope
Quando o resultado de uma tool MCP externa chegar empacotado (um objeto com o campo `text`, uma lista desses objetos, ou o envelope do protocolo com a lista `content` e, opcionalmente, conteúdo estruturado), o frontend SHALL localizar o JSON de domínio dentro dele (conteúdo estruturado quando existir; senão o JSON contido no primeiro texto) antes de decidir se o resultado é uma UI conhecida.

#### Scenario: Texto empacotado em objeto
- **WHEN** o resultado é um objeto `{"text": "<JSON>"}` cujo JSON tem `type: "vehicle_list"`
- **THEN** o chat exibe os cards de veículo

#### Scenario: Lista de textos empacotados
- **WHEN** o resultado é uma lista de objetos com `text` e o primeiro contém um JSON com tipo conhecido
- **THEN** o chat usa esse JSON

#### Scenario: Envelope com conteúdo estruturado
- **WHEN** o envelope traz conteúdo estruturado com um tipo conhecido
- **THEN** o chat usa o conteúdo estruturado

#### Scenario: Resultado de texto comum
- **WHEN** o resultado traz apenas texto que não é JSON de um tipo conhecido
- **THEN** o resultado é tratado como uma chamada de tool comum

### Requirement: Price formatting by the component
Os componentes SHALL formatar valores monetários a partir do número recebido, em reais no padrão brasileiro (por exemplo `R$ 89.900,00`), e SHALL NOT depender de um texto de preço vindo da tool.

#### Scenario: Preço numérico
- **WHEN** um item chega com preço 89900
- **THEN** o card mostra o valor formatado em reais

#### Scenario: Preço anterior
- **WHEN** um produto chega com preço anterior maior que o atual
- **THEN** o card mostra o preço anterior riscado e o atual em destaque

### Requirement: Vehicle card content
O card de veículo SHALL mostrar imagem, marca e modelo com a versão, ano, quilometragem, combustível, câmbio, preço e até um número limitado de opcionais, indicando quando há mais; campos ausentes SHALL ser omitidos sem deixar espaços vazios.

#### Scenario: Muitos opcionais
- **WHEN** o veículo tem mais opcionais que o limite exibido
- **THEN** o card mostra os primeiros e um indicador de quantos há a mais

#### Scenario: Campo ausente
- **WHEN** o veículo não tem quilometragem
- **THEN** o card omite esse campo sem lacuna

### Requirement: Product card content
O card de produto SHALL mostrar imagem, nome, marca, preço (e preço anterior quando houver), avaliação média com número de avaliações, indicação de disponibilidade e uma lista curta de atributos; produto esgotado SHALL ser indicado como indisponível.

#### Scenario: Produto esgotado
- **WHEN** o estoque é zero
- **THEN** o card indica indisponível

#### Scenario: Produto com avaliação
- **WHEN** o produto tem avaliação 4,6 e 128 avaliações
- **THEN** o card mostra a nota e a quantidade

### Requirement: Buy button without action
Os cards de produto e de veículo SHALL exibir um botão de compra que, nesta versão, não dispara nenhuma ação: não envia mensagem ao chat, não faz requisição e não abre links.

#### Scenario: Clique no botão
- **WHEN** o usuário clica no botão de compra de um card
- **THEN** nada acontece além do feedback visual do botão, e nenhuma requisição ou mensagem é enviada

### Requirement: Financing simulation summary
O resumo de `financing_simulation` SHALL mostrar o veículo, preço, entrada, valor financiado, número de parcelas, valor da parcela, taxa mensal e total pago, formatados pelo componente.

#### Scenario: Simulação válida
- **WHEN** o resultado é uma simulação válida
- **THEN** o chat exibe o resumo com os valores formatados em reais

### Requirement: Safe rendering of domain data
Textos vindos das tools SHALL ser exibidos como texto, nunca como HTML; as listas SHALL ter tamanho máximo validado no schema (itens, opcionais e atributos) e textos longos SHALL ser truncados na exibição.

#### Scenario: Texto com marcação
- **WHEN** um nome de produto contém `<script>` ou `<b>`
- **THEN** o card exibe os caracteres literalmente, sem interpretar HTML

#### Scenario: Lista acima do máximo
- **WHEN** o resultado traz mais itens que o máximo do schema
- **THEN** o resultado é tratado como inválido e cai no cartão genérico
