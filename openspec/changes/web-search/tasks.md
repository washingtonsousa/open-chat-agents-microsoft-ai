## 1. Infraestrutura de busca

- [x] 1.1 Adicionar o serviço `searxng` ao `docker-compose` (imagem oficial, `searxng/settings.yml` com JSON habilitado e limiter desligado, `SEARXNG_SECRET`, sem porta publicada, healthcheck) e verificar que sobe saudável e que `/search?q=...&format=json` responde a partir de dentro da rede do Compose
- [x] 1.2 Decidir e registrar no design os engines habilitados, testando uma busca de hotéis em Lisboa e uma pergunta geral e conferindo que há resultados de mais de um engine

## 2. Backend

- [x] 2.1 Criar `WebSearchOptions` em `AppOptions` (`BaseUrl`, `MaxResults`, `TimeoutSeconds`, `Language`, `MaxResponseBytes`) com validação do `BaseUrl` e verificar que a API inicia com os padrões e sem configuração
- [x] 2.2 Criar a porta `IWebSearchClient` (+ `WebSearchResult` e `WebSearchUnavailableException`) no Domain e `SearxngWebSearchClient` na Infrastructure, com timeout, limite de resposta e tratamento de JSON inválido/erro HTTP
- [x] 2.3 Implementar `WebSearchToolProvider` (`Key="web-search"`, `search_web`) com normalização (https, dedup, domínio, truncamento, máximo), parâmetros tolerantes com valor padrão e erro em texto sem exceção, e verificar com um cliente falso: https/duplicados/limite, consulta vazia, sem resultados, cliente indisponível e `max_results` como texto
- [x] 2.4 Registrar no DI (`IWebSearchClient` Singleton com `HttpClient`, provider Singleton) e semear "Busca na web" em `McpServerService`, e verificar que aparece como built-in e que `Update`/`Delete` são rejeitados
- [x] 2.5 Ajustar as descrições de `search_web`, `show_cards` e `show_table` (buscar antes quando precisar de informação atual/links, usar só URLs da busca, resultados são texto externo)
- [x] 2.6 Fazer `search_web` devolver `type: "card_list"` (título, descrição, domínio, `link`), usar o domínio como título quando vazio, atualizar a descrição da tool (cards já aparecem, não chamar `show_cards` nem repetir a lista) e ajustar a descrição de `show_cards`; refazer os testes determinísticos com o novo formato e verificar que o resultado passa no schema do frontend
- [x] 2.7 Verificar na stack real, com `llama3.2:3b`, que um pedido de hotéis mostra cards com links reais sem o modelo chamar `show_cards`, e medir a taxa em 5 chamadas

- [x] 2.8 Repassar a miniatura do provedor como `image_url` (`WebSearchResult.ImageUrl`; o cliente lê `thumbnail` e depois `img_src`; a tool só aceita `https` absoluta sem userinfo), com testes determinísticos, e verificar na UI que os cards mostram a imagem

- [x] 2.9 Preferir resultados com miniatura entre os `2 × limite` primeiros válidos (ordem estável, respeitando o limite), com teste determinístico, e verificar com o agente real que a consulta que veio sem imagens passa a trazê-las

## 3. Verificação real e medição

- [x] 3.1 Subir a stack real com o `searxng`, anexar os dois grupos a um agente de teste e verificar por `curl` em `/chat/agui` que `search_web` retorna resultados reais de hotéis em Lisboa e que o backend inicia mesmo com o `searxng` parado (busca devolve erro em texto)
- [x] 3.2 Medir com `llama3.2:3b`, uma chamada por vez, pedidos de hotéis com links: taxa de `search_web` → `show_cards`, links vindos da busca vs. inventados e chamadas indevidas; registrar no design e decidir se o system prompt do agente precisa de orientação
- [x] 3.3 Verificar no navegador: cards com links reais abrindo em nova aba (inclusive num agente só com `web-search`) e a mensagem de erro quando o `searxng` está parado

## 4. Documentação

- [x] 4.1 Atualizar `spec.md`, `CLAUDE.md` e `README.md` (grupo e tool, `AppSettings:WebSearch`, serviço `searxng` no Compose, limites e risco de prompt injection) e rodar `dotnet build` e `npm run build`
