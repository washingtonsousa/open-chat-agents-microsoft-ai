## ADDED Requirements

### Requirement: Component registry
O frontend SHALL manter um registry fechado que mapeia o `type` de um resultado de tool de UI para um componente (`card_list`, `table`), e SHALL renderizar apenas tipos registrados.

#### Scenario: Resultado de card list
- **WHEN** chega um `TOOL_CALL_RESULT` de `show_cards` com `type: "card_list"` válido
- **THEN** o chat mostra a lista de cards no lugar do cartão de atividade, na ordem em que o evento ocorreu entre os textos

#### Scenario: Tipo desconhecido
- **WHEN** o resultado tem um `type` que não está no registry
- **THEN** o chat mostra o cartão de atividade da tool, sem erro de renderização

### Requirement: Client-side validation with fallback
O frontend SHALL validar o resultado com um schema (Zod) antes de renderizar, e SHALL cair no cartão de atividade, com o erro de validação e o JSON recebido expansíveis, quando a validação falhar.

#### Scenario: JSON inválido
- **WHEN** o resultado de `show_cards` não passa na validação
- **THEN** a tela continua funcionando e mostra o cartão de atividade com o motivo da falha

#### Scenario: Resultado em texto (erro da tool)
- **WHEN** a tool devolve uma mensagem de erro em texto
- **THEN** o cartão de atividade mostra o texto e o modelo pode chamar de novo

### Requirement: Link and image safety
O frontend SHALL renderizar links apenas com esquema `https`, com `rel="noopener noreferrer"` e `target="_blank"`, e imagens apenas de URLs `https`; todo texto vindo do modelo SHALL ser renderizado como texto, nunca como HTML.

#### Scenario: Texto com HTML
- **WHEN** um título contém `<script>` ou `<img onerror=...>`
- **THEN** aparece como texto literal e nada é executado

#### Scenario: Imagem que não carrega
- **WHEN** a imagem de um card falha ao carregar
- **THEN** o card é exibido sem a imagem

### Requirement: Live-only rendering in this stage
A UI gerada SHALL aparecer durante o turno e, ao fim, permanecer visível até a conversa ser recarregada; ao reabrir a sessão, o histórico mostra apenas o texto persistido.

#### Scenario: Reabrir a conversa
- **WHEN** o usuário recarrega a página da conversa
- **THEN** as mensagens aparecem só com o texto, sem os cards
