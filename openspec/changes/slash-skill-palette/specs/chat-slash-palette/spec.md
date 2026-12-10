## ADDED Requirements

### Requirement: Open the palette with a slash
O campo de mensagem SHALL abrir uma paleta de skills quando o texto, a partir do início, for uma barra seguida de zero ou mais caracteres sem espaço, e SHALL fechá-la quando essa condição deixar de valer.

#### Scenario: Barra no início
- **WHEN** o usuário digita `/` com o campo vazio
- **THEN** a paleta abre listando as skills

#### Scenario: Barra no meio do texto
- **WHEN** o usuário digita `/` depois de outro texto
- **THEN** a paleta não abre

#### Scenario: Filtro
- **WHEN** o usuário digita `/code`
- **THEN** a paleta mostra apenas as skills cujo nome contém "code", sem diferenciar maiúsculas

#### Scenario: Nenhuma skill corresponde
- **WHEN** nenhuma skill corresponde ao filtro
- **THEN** a paleta mostra "Nenhuma skill encontrada" e Enter envia o texto normalmente

### Requirement: Keyboard navigation
Com a paleta aberta, as setas SHALL mover a seleção, Enter ou Tab SHALL escolher a skill destacada, e Esc SHALL fechar a paleta, sem enviar a mensagem; Enter sem a paleta aberta SHALL continuar enviando a mensagem.

#### Scenario: Escolher com Enter
- **WHEN** a paleta está aberta com uma skill destacada e o usuário pressiona Enter
- **THEN** a skill é escolhida e a mensagem não é enviada

#### Scenario: Esc
- **WHEN** o usuário pressiona Esc com a paleta aberta
- **THEN** a paleta fecha e o texto digitado é mantido

### Requirement: Selected skills as chips
Escolher uma skill SHALL removê-la do texto digitado (a parte `/filtro`), mostrá-la como chip removível acima do campo, e permitir até 3 chips; a mensagem SHALL continuar exigindo texto para ser enviada.

#### Scenario: Escolher uma skill
- **WHEN** o usuário escolhe `code-review` na paleta
- **THEN** o campo fica sem a parte `/code`, e um chip "code-review" aparece acima do campo

#### Scenario: Remover o chip
- **WHEN** o usuário remove o chip
- **THEN** a skill deixa de ser enviada com a mensagem

#### Scenario: Limite de skills
- **WHEN** já há 3 chips e o usuário tenta escolher outra
- **THEN** a paleta informa o limite e não adiciona a skill

#### Scenario: Skill já escolhida
- **WHEN** a skill já tem um chip
- **THEN** ela aparece desabilitada na paleta

### Requirement: Imported skills are marked
A paleta e os chips SHALL exibir o selo "importada" nas skills importadas.

#### Scenario: Skill importada na lista
- **WHEN** a paleta lista uma skill importada
- **THEN** o item mostra o selo "importada"

### Requirement: Show used skills in the history
A bolha da mensagem do usuário SHALL exibir um chip "skill: nome" para cada skill usada, tanto durante a conversa quanto ao recarregar o histórico.

#### Scenario: Recarregar a conversa
- **WHEN** o usuário reabre uma sessão em que um turno usou `code-review`
- **THEN** a mensagem do usuário mostra o chip "skill: code-review"

### Requirement: Palette failure does not block chat
Se a lista de skills não puder ser carregada, a paleta SHALL mostrar uma mensagem de erro e o envio normal de mensagens SHALL continuar funcionando.

#### Scenario: Falha ao carregar skills
- **WHEN** a requisição de skills falha ao abrir a paleta
- **THEN** a paleta mostra o erro e o usuário ainda pode enviar a mensagem digitada
