# Tasks

## 1. Base comum dos mocks

- [x] 1.1 Criar `mocks/OpenChatAgents.Lab.Common` e um projeto de testes (`mocks/OpenChatAgents.Lab.Tests`) com a conversão tolerante de argumentos (número como texto, "150.000", texto inválido → ausente), o teto de itens e o cálculo de financiamento pela tabela Price com taxa mensal fixa de 1,49%, e verificar com testes: conversão de entradas válidas e inválidas, parcela e total para casos conhecidos, entrada negativa/igual ou maior que o preço e prazo fora de 6 a 72

## 2. Mock de carros

- [x] 2.1 Criar `mocks/OpenChatAgents.Lab.Cars` (ASP.NET Core, `ModelContextProtocol.AspNetCore`, uma rota `/mcp` sem estado, `IDbContextFactory` com SQLite) e confirmar o nome da opção de transporte sem sessão na versão 2.2.0; verificar que `dotnet build` passa e que o serviço responde a `initialize`/`tools/list` por HTTP
- [x] 2.2 Modelar e semear o catálogo (pelo menos 20 veículos de 6 marcas, preço numérico em BRL, opcionais, chave de imagem) de forma idempotente por `id`; verificar com teste que a segunda partida não duplica e que todas as chaves de imagem seguem o formato permitido
- [x] 2.3 Implementar `search_cars`, `get_car`, `compare_cars` e `simulate_financing` com parâmetros planos e valores padrão, resultados `vehicle_list`/`table`/`financing_simulation` só com dados de domínio, e erros ou "nada encontrado" como texto corrigível; verificar com testes de cada requisito do spec (filtros, ordenação por preço, teto 12, consulta vazia, id inexistente, 1 ou 5 ids, entrada inválida) e por `tools/call` real contra o serviço
- [x] 2.4 Verificar na stack real o que uma tool MCP externa entrega ao stream AG-UI e ao modelo (envelope `CallToolResult`, `structuredContent` presente ou não, se o texto chega duplicado ao modelo), registrando o formato observado no design e decidindo se `structuredContent` será usado; verificar capturando o `TOOL_CALL_RESULT` de `/chat/agui` com um agente que use o mock cadastrado
- [x] 2.5 Adicionar o `Dockerfile` do mock de carros e verificar que a imagem builda e que o contêiner responde ao healthcheck com o banco em volume nomeado

## 3. Mock de produtos

- [x] 3.1 Criar `mocks/OpenChatAgents.Lab.Shop` com o mesmo esqueleto (MCP sem estado, SQLite, `Dockerfile`) e o seed idempotente de pelo menos 36 produtos em 6 categorias com preço, preço anterior opcional, estoque, avaliação, atributos e chave de imagem; verificar o build, o healthcheck e que a segunda partida não duplica
- [x] 3.2 Implementar `search_products` (texto, categoria, faixa de preço, ordenação por relevância ou avaliação, teto 12, categoria inexistente listando as válidas), `get_product` e `check_stock` (texto JSON simples sem `type`); verificar com testes de cada requisito do spec e por `tools/call` real contra o serviço

## 4. Imagens do laboratório

- [x] 4.1 Obter as imagens do seed (com a sua autorização explícita antes de qualquer download, ou arquivos fornecidos por você), guardá-las em `mocks/` com um arquivo de atribuição de autor e licença e conferir que cada chave do seed tem arquivo; verificar com um teste que lista chaves sem arquivo e arquivos sem chave
- [x] 4.2 Implementar em `Lab.Common` o envio idempotente das imagens ao MinIO sob `lab/` (no mesmo bucket da plataforma), tolerante a falhas com tentativa extra em segundo plano, e ligar nos dois mocks; verificar com o MinIO da stack que as imagens aparecem sob `lab/`, que a segunda partida não reenvia e que o mock inicia com o MinIO parado
- [x] 4.3 Criar no backend o controller anônimo `GET /api/v1/lab-assets/{**key}` (regex de chave, extensões permitidas, prefixo `lab/`, 404 sem tocar o armazenamento para chave inválida, `Content-Type` pela extensão, cache público e `nosniff`); verificar por `curl` com imagem existente, inexistente, `..`, barra dupla, `kb/...`, extensão `.html` e sem token, e atualizar `spec.md` e `CLAUDE.md` com a rota e a regra de que ela só serve `lab/`

## 5. Frontend de domínio

- [x] 5.1 Abrir o envelope MCP em `parseGenerativeUi` (usar `structuredContent` com `type` ou o JSON do primeiro texto, sem alterar o caminho das tools nativas) conforme o formato observado em 2.4; verificar com `npm run build` e no navegador que uma tool nativa (`show_cards`) continua renderizando e que uma tool MCP externa com texto comum continua como cartão de atividade
- [x] 5.2 Criar os schemas zod de `vehicle_list`, `product_list` e `financing_simulation` (máximos de itens, opcionais e atributos), o resolvedor da chave de imagem (regex igual à do servidor, `BASE_URL` + rota de ativos, URL externa recusada) e o formatador de reais; verificar com `npm run build` e casos de entrada válidos, inválidos e com URL externa em `image`
- [x] 5.3 Implementar `VehicleCard`, `ProductCard` e `FinancingSummary` (campos omitidos sem lacuna, opcionais com "+N", preço anterior riscado, indisponível, avaliação, imagem ocultada em falha, botão de compra sem ação, texto sempre como texto) e registrar no `registry.tsx`; verificar no navegador com resultados reais dos mocks (carros, produtos, simulação), com um nome contendo `<b>` e com a imagem faltando
- [x] 5.4 Atualizar `CLAUDE.md` (seção de generative UI: tipos de domínio, envelope MCP, chave de imagem e rota de ativos, botão de compra sem ação) e `spec.md`, e verificar que os caminhos e nomes citados existem

## 6. Compose e verificação real

- [x] 6.1 Adicionar `mock-cars` e `mock-shop` ao `docker-compose.yml` sob o perfil `lab` (sem porta no host, healthcheck, volume do SQLite e variáveis do MinIO) e verificar que `docker-compose up` sem o perfil não os inicia e que com `--profile lab` ambos ficam saudáveis e inacessíveis pelo host
- [x] 6.2 Cadastrar os dois servidores na tela de Servidores MCP (`http://mock-cars:8080/mcp`, `http://mock-shop:8080/mcp`), anexar a um agente de teste e verificar no navegador as jornadas: busca de carros com filtros, comparação, simulação de financiamento e busca de produtos, com imagens carregando pela rota de ativos; depois apagar o agente de teste
- [x] 6.3 Medir com `llama3.2:3b`, uma chamada por vez, pelo menos cinco pedidos por jornada (carros e produtos): ferramenta correta chamada, argumentos válidos, cards exibidos, texto que repete ou inventa preços e chamadas indevidas; registrar no design e ajustar só as descrições das tools se preciso
- [x] 6.4 Documentar o laboratório em `README.md` e `spec.md` (perfil `lab`, URLs para cadastro, dados do seed, taxa de financiamento, limitações medidas) e rodar `dotnet build` dos mocks e do backend e `npm run build` do frontend
