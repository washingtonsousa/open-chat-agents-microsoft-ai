## Why

Os agentes só sabem o que o modelo lembra. Pedir "hotéis em Lisboa" gera nomes plausíveis, mas links e imagens inventados, mesmo com os cards do `generative-ui` prontos para exibi-los. Uma ferramenta de busca na web, gratuita e sem chave de API, deixa o modelo trazer resultados reais e usar apenas URLs que a busca devolveu.

## What Changes

- Novo grupo built-in **"Busca na web"** (`web-search`) com a tool `search_web(query, max_results)`, que devolve resultados enxutos (título, URL `https`, trecho curto, domínio) ou um texto de erro corrigível, nunca exceção. Aparece em Servidores MCP e é anexável ao agente como os demais built-ins.
- Novo container **SearXNG** (metabuscador open source, sem chave e sem custo) no `docker-compose`, acessível só pela rede interna do Compose, sem porta publicada no host.
- Porta de domínio `IWebSearchClient`, implementada na Infrastructure por HttpClient contra o SearXNG, configurada em `AppSettings:WebSearch`.
- Orientação para o modelo encadear `search_web` → `show_cards` usando só URLs devolvidas pela busca (descrições das tools).
- Fora de escopo: imagens além da miniatura que o próprio provedor já devolve (sem buscar a imagem de capa das páginas), preço/disponibilidade de hotel (exige API de hotéis), leitura/scraping de páginas, cache persistente, busca de imagens.

## Capabilities

### New Capabilities
- `web-search-tool`: o grupo built-in e a tool `search_web` (contrato, limites, tratamento de erro, tratamento de resultados como dado não confiável).
- `web-search-infrastructure`: o SearXNG no Compose, a configuração e o cliente que o consulta.

### Modified Capabilities

## Impact

- Backend: `IWebSearchClient` (Domain), `SearxngWebSearchClient` (Infrastructure), `WebSearchToolProvider` (Infrastructure), `AppOptions.WebSearch`, DI em `Program.cs`, seed em `McpServerService`.
- Docker: serviço `searxng` + `searxng/settings.yml`; variáveis do `backend`.
- Docs: `spec.md`, `CLAUDE.md`, `README.md`.
- Sem mudança de banco nem de frontend.
