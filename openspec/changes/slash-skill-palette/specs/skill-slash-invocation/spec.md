## ADDED Requirements

### Requirement: Per-turn skill invocation
O servidor SHALL aceitar uma lista opcional de ids de skills junto com a mensagem do usuário (`skill_ids` em `/chat/stream`, `forwardedProps.skillIds` em `/chat/agui`) e SHALL incluir o conteúdo de cada skill no prompt apenas do turno em curso, como mensagem de sistema anterior à mensagem do usuário.

#### Scenario: Turno com uma skill
- **WHEN** o usuário envia uma mensagem com o id de uma skill existente
- **THEN** o modelo recebe o conteúdo dessa skill nesse turno e a resposta é transmitida normalmente

#### Scenario: Turno seguinte sem skill
- **WHEN** o usuário envia a mensagem seguinte sem ids de skill
- **THEN** o conteúdo da skill invocada antes não é incluído no prompt

#### Scenario: Skill já anexada ao agente
- **WHEN** a skill pedida já está anexada ao agente
- **THEN** o turno funciona sem duplicar a skill no prompt

### Requirement: Validate invoked skills
O servidor SHALL rejeitar, antes de iniciar o stream e sem criar mensagem, uma requisição que cite uma skill inexistente, ids repetidos em excesso ou mais de 3 skills.

#### Scenario: Skill inexistente
- **WHEN** a requisição traz um id de skill que não existe
- **THEN** o servidor responde com erro de validação e nenhuma mensagem é gravada

#### Scenario: Mais de 3 skills
- **WHEN** a requisição traz 4 ids de skill
- **THEN** o servidor responde com erro de validação

#### Scenario: Ids duplicados
- **WHEN** a requisição repete o mesmo id
- **THEN** a skill é aplicada uma única vez

### Requirement: Record the skills used on the message
O servidor SHALL gravar, na mensagem do usuário, os nomes das skills aplicadas no momento do uso, e SHALL devolvê-los no campo `skills` de toda resposta de mensagem (stream e histórico), com lista vazia quando não houver.

#### Scenario: Histórico mostra as skills
- **WHEN** o histórico de uma sessão é carregado depois de um turno com skill
- **THEN** a mensagem do usuário traz o nome da skill em `skills`

#### Scenario: Skill renomeada ou apagada depois
- **WHEN** a skill é renomeada ou excluída após o uso
- **THEN** a mensagem continua exibindo o nome que a skill tinha quando foi usada

#### Scenario: Mensagem sem skill
- **WHEN** o turno não usou skills
- **THEN** `skills` é uma lista vazia

### Requirement: Invocation does not change moderation or the agent
A moderação SHALL continuar avaliando apenas o texto digitado pelo usuário, e a invocação SHALL NOT alterar as skills anexadas ao agente nem o texto gravado da mensagem.

#### Scenario: Texto gravado
- **WHEN** o usuário envia "revise este código" com a skill `code-review`
- **THEN** o conteúdo da mensagem gravada é "revise este código", sem o conteúdo da skill
