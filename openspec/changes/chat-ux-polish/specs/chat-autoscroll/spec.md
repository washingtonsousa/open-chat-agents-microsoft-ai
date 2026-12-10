# Spec Delta

## Purpose

Define quando o chat acompanha automaticamente o fim da conversa durante o streaming e quando deixa o usuário rolar livremente, para que ele possa reler o que já foi gerado sem ser puxado para baixo.

## ADDED Requirements

### Requirement: Follow the end only while the user is near it
O chat SHALL acompanhar o fim da conversa enquanto chegam novas mensagens, tokens, cards ou tabelas somente quando o usuário está a uma distância pequena do fim (limiar fixo de cerca de 80 px). Fora dessa distância, o chat SHALL NOT alterar a posição de rolagem.

#### Scenario: Usuário no fim durante o streaming
- **WHEN** o usuário está no fim da conversa e a resposta continua sendo gerada
- **THEN** a visualização acompanha o novo conteúdo e o fim permanece visível

#### Scenario: Usuário rola para cima durante o streaming
- **WHEN** o usuário rola para cima, além do limiar, enquanto a resposta é gerada
- **THEN** a posição de rolagem dele não é alterada pelos novos tokens e ele consegue ler o conteúdo anterior

#### Scenario: Usuário volta ao fim
- **WHEN** o usuário rola de volta até ficar dentro do limiar do fim
- **THEN** o chat volta a acompanhar o novo conteúdo

### Requirement: Scroll animation does not fight the user
Durante o streaming, o ajuste de posição para acompanhar o fim SHALL ser imediato (sem animação suave por token), para que a animação não dispute a posição com a rolagem do usuário.

#### Scenario: Tokens chegando rapidamente
- **WHEN** vários tokens chegam em sequência e o usuário está no fim
- **THEN** o fim permanece visível sem animações empilhadas e sem tremor

### Requirement: Jump-to-end control
Quando o chat estiver fora do limiar do fim e houver conteúdo abaixo, o sistema SHALL exibir um controle "Ir para o fim"; ao acioná-lo, o chat SHALL rolar até o fim e voltar a acompanhar o novo conteúdo. O controle SHALL deixar de ser exibido quando o usuário estiver no fim.

#### Scenario: Controle aparece ao subir
- **WHEN** o usuário rola para cima durante uma resposta em andamento
- **THEN** o controle "Ir para o fim" fica visível

#### Scenario: Controle leva ao fim
- **WHEN** o usuário aciona "Ir para o fim"
- **THEN** o chat rola até o fim, o controle some e o acompanhamento é retomado

#### Scenario: Controle oculto no fim
- **WHEN** o usuário está dentro do limiar do fim
- **THEN** o controle não é exibido

### Requirement: Sending a message resumes following
Ao enviar uma mensagem, o chat SHALL rolar até o fim e voltar a acompanhar a resposta, mesmo que o usuário estivesse mais acima. Ao abrir ou trocar de sessão, o chat SHALL posicionar a conversa no fim.

#### Scenario: Envio depois de ler o histórico
- **WHEN** o usuário está no meio do histórico e envia uma mensagem
- **THEN** o chat rola até o fim e acompanha a resposta que chega

#### Scenario: Troca de sessão
- **WHEN** o usuário seleciona outra sessão
- **THEN** a conversa carregada é posicionada no fim
