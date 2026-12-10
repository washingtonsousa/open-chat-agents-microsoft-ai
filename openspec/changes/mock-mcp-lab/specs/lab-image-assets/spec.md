# Spec Delta

## Purpose

Armazenar e entregar as imagens dos mocks do laboratório pela própria plataforma, para que os cards mostrem fotos sem depender de hosts externos e sem afrouxar a regra de links e imagens apenas https do frontend.

## ADDED Requirements

### Requirement: Image seed into object storage
Na partida, cada servidor de mock SHALL enviar suas imagens para o armazenamento de objetos da plataforma sob o prefixo `lab/` (por exemplo `lab/cars/<arquivo>`), de forma idempotente (não reenviar o que já existe), e SHALL continuar funcionando se o armazenamento estiver indisponível, registrando um aviso.

#### Scenario: Primeira partida
- **WHEN** o mock inicia e o armazenamento está disponível
- **THEN** todas as imagens do seed existem sob `lab/` no armazenamento

#### Scenario: Partida repetida
- **WHEN** o mock reinicia com as imagens já enviadas
- **THEN** nada é reenviado

#### Scenario: Armazenamento indisponível
- **WHEN** o armazenamento não responde na partida
- **THEN** o mock inicia e as tools funcionam, e os cards ficam sem imagem

### Requirement: Restricted anonymous image route
A API SHALL expor uma rota de leitura anônima de imagens do laboratório que só entrega objetos sob o prefixo `lab/`, com extensão de imagem permitida (jpg, jpeg, png, webp) e chave composta apenas por letras minúsculas, dígitos, hífen, sublinhado e barras simples; qualquer outra chave SHALL resultar em 404, sem acessar o armazenamento.

#### Scenario: Imagem existente
- **WHEN** o navegador pede uma chave válida que existe
- **THEN** a API devolve a imagem com o tipo de conteúdo correto e cabeçalho de cache

#### Scenario: Tentativa de sair do prefixo
- **WHEN** a chave contém `..`, uma barra inicial, uma barra dupla ou aponta para fora de `lab/`
- **THEN** a API responde 404 sem consultar o armazenamento

#### Scenario: Arquivo que não é imagem
- **WHEN** a chave termina em uma extensão não permitida
- **THEN** a API responde 404

#### Scenario: Imagem inexistente
- **WHEN** a chave é válida mas o objeto não existe
- **THEN** a API responde 404

### Requirement: Image key resolution in the frontend
Os componentes de domínio SHALL montar a URL da imagem a partir da chave de ativo e da base da API, e SHALL NOT aceitar uma URL completa nesse campo; uma chave fora do formato permitido ou uma imagem que falhe ao carregar SHALL ser ocultada sem quebrar o card.

#### Scenario: Chave válida
- **WHEN** o item traz a chave `cars/civic-2022.jpg`
- **THEN** o card carrega a imagem pela rota de ativos da API

#### Scenario: URL externa no campo de imagem
- **WHEN** o item traz `https://exemplo.com/foto.jpg` no campo de imagem
- **THEN** nenhuma imagem é carregada e o card é exibido sem imagem

#### Scenario: Falha ao carregar
- **WHEN** a rota responde 404 ou a conexão falha
- **THEN** o espaço da imagem é ocultado e o resto do card permanece
