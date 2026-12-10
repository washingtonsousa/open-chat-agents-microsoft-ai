## ADDED Requirements

### Requirement: SearXNG service in Docker Compose
O `docker-compose` SHALL incluir um serviço `searxng` (imagem oficial) acessível apenas pela rede interna do Compose, sem porta publicada no host, com o formato JSON habilitado e sem limitador de requisições, e o backend SHALL poder consultá-lo pelo nome do serviço.

#### Scenario: Subir a stack
- **WHEN** a stack sobe com `docker-compose up`
- **THEN** o serviço `searxng` fica saudável e o backend alcança sua API de busca em JSON

#### Scenario: Acesso externo
- **WHEN** alguém tenta acessar o SearXNG pelo host
- **THEN** não há porta publicada para conectar

### Requirement: Configuration only from settings
A URL base, o máximo de resultados, o timeout e o idioma da busca SHALL vir apenas de `AppSettings:WebSearch`, e SHALL NOT ser influenciáveis pelo modelo nem por entrada do usuário.

#### Scenario: Valores padrão
- **WHEN** nenhuma configuração é informada
- **THEN** a API usa padrões seguros (máximo pequeno, timeout curto) e a aplicação inicia

#### Scenario: Modelo tenta indicar outro endereço
- **WHEN** a consulta do modelo contém uma URL
- **THEN** ela é tratada apenas como texto da consulta e nunca como endereço de requisição

### Requirement: Bounded and resilient client
O cliente de busca SHALL aplicar timeout curto, ler no máximo um tamanho limitado de resposta, tratar JSON inválido e códigos de erro como indisponibilidade, e SHALL NOT derrubar o turno de chat.

#### Scenario: Resposta inválida
- **WHEN** o SearXNG devolve algo que não é JSON válido
- **THEN** o cliente sinaliza indisponibilidade e a tool devolve o texto de erro

#### Scenario: Timeout
- **WHEN** o SearXNG excede o timeout
- **THEN** o cliente aborta a requisição e a tool devolve o texto de erro
