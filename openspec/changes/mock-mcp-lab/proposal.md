## Why

Para demonstrar jornadas inteligentes (busca, comparação, simulação e recomendação por um agente) o projeto precisa de dados com cara de produto real. Hoje só existem tools genéricas (data/hora, arquivos, busca na web) e cards sem preço, opcionais ou ficha técnica. Dois servidores MCP de mock, um de carros e um de produtos de e-commerce, com banco semeado e imagens próprias, formam um laboratório estável, offline e reproduzível, sem depender de APIs de terceiros.

## What Changes

- **Dois servidores MCP de mock**, cada um um serviço ASP.NET Core independente (fora da solução do backend), com banco SQLite semeado na primeira partida:
  - **Carros:** catálogo com marca, modelo, ano, quilometragem, combustível, câmbio, carroceria, preço numérico em BRL, opcionais e imagem; tools de busca com filtros, detalhe, comparação e simulação de financiamento.
  - **Produtos:** catálogo de e-commerce com categorias variadas, preço, estoque, avaliação e imagem; tools de busca com filtros, detalhe e consulta de estoque.
- **As tools devolvem dados de domínio, não layout.** Preço é numérico, imagem é uma chave de ativo, e nenhum campo descreve apresentação. Quem decide como exibir é o frontend.
- **Tipos de domínio no registry de UI do frontend:** `vehicle_list`, `product_list` e `financing_simulation`, cada um com schema, componente e reconhecimento pelo conteúdo do resultado, como o registry atual. O preço é formatado no componente. O botão de compra aparece nos cards, sem ação por enquanto.
- **Imagens servidas pela plataforma:** o seed dos mocks sobe as fotos para o MinIO; uma rota anônima e restrita do backend as entrega ao navegador; o frontend monta a URL a partir da chave do ativo, sem aceitar URLs externas nesses tipos.
- **Reconhecimento do resultado MCP no frontend:** o resultado de uma tool MCP externa chega como o envelope do protocolo (conteúdo em texto e, opcionalmente, conteúdo estruturado); o frontend passa a abrir o envelope antes de procurar o `type`.
- **Compose:** os dois mocks sobem apenas no perfil `lab`, sem porta publicada no host, para não pesar na stack padrão.
- Fora de escopo: identidade de usuário, carrinho, compra, agendamento e qualquer estado por sessão; mapeamento configurável de campos para MCPs de terceiros (evolução futura); busca de imagens na web; semear servidores MCP automaticamente na plataforma (o cadastro dos mocks é feito pela tela de Servidores MCP).

## Capabilities

### New Capabilities
- `mock-cars-mcp`: o servidor MCP de carros (catálogo semeado, tools, formato dos resultados e limites).
- `mock-shop-mcp`: o servidor MCP de produtos de e-commerce (catálogo semeado, tools, formato dos resultados e limites).
- `domain-ui-cards`: os tipos de domínio do registry de UI (veículos, produtos, simulação de financiamento), o reconhecimento do envelope de resultado MCP e o comportamento dos cards.
- `lab-image-assets`: o armazenamento e a entrega das imagens dos mocks (MinIO, rota anônima restrita e resolução da chave no frontend).

### Modified Capabilities

## Impact

- Novos projetos em `mocks/` (carros e produtos, cada um com `Dockerfile`, seed e imagens), fora de `backend/`.
- Backend: um controller anônimo e restrito de ativos do laboratório, usando `IObjectStore` e uma seção de configuração; sem migração.
- Frontend: schemas, componentes (`VehicleCard`, `ProductCard`, resumo de financiamento), registry e abertura do envelope MCP em `registry.tsx`.
- Docker: dois serviços no perfil `lab`; variáveis de acesso ao MinIO para o seed das imagens.
- Docs: `spec.md`, `CLAUDE.md` e `README.md`.
- Depende de `generative-ui` (registry) e, para a verificação, do `chat-ux-polish` apenas por conveniência visual, sem dependência técnica.
