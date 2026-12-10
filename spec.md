# Especificação técnica — Open Chat Agents (.NET)

> Documento de referência completo do projeto: objetivo, stack, arquitetura, estrutura de pastas, modelo de dados, API, convenções e infraestrutura. Para instruções operacionais rápidas (comandos, gotchas) veja [CLAUDE.md](CLAUDE.md); para quickstart e visão geral orientada a quem chega no repo, veja [README.md](README.md).

---

## 1. Objetivo

Uma plataforma de chat com agentes de IA configuráveis, com RAG (Retrieval-Augmented Generation) de verdade, ferramentas MCP (Model Context Protocol) externas e embutidas, orquestração multi-agente, skills reutilizáveis, visão computacional no chat, observabilidade de LLM de ponta a ponta, e um modelo de acesso que cobre tanto usuários humanos (login/senha) quanto integrações programáticas (client_id/client_secret).

É um **porte .NET** do POC Python `open-chat-agents` (`../Chat Bot Com Rag e Front`), reescrito sobre **ASP.NET Core 10** + **Microsoft Agent Framework** no lugar de FastAPI + LangChain/LangGraph, e estendido com capacidades que o projeto original nunca teve:

- Bases de conhecimento (RAG) com upload de documentos, chunking configurável, embeddings e busca vetorial.
- Autenticação com login/senha (JWT + Argon2id) e uma segunda via de acesso para aplicações externas (OAuth2 client-credentials).
- Um worker dedicado, orientado a eventos, para o pipeline de ingestão de documentos.
- Servidores MCP externos (remotos, com ou sem autenticação) **e embutidos** (filesystem, data/hora, criador de skills), todos anexáveis a agentes como ferramentas pela mesma tela.
- Skills — instruções reutilizáveis em markdown, criáveis por um editor na UI ou pelo próprio chat, anexáveis a agentes.
- Orquestração multi-agente — um agente pode consultar outros agentes existentes como ferramenta.
- Visão computacional no chat — anexar imagens quando o modelo do agente suportar.
- Um painel inicial (dashboard) com visão geral e ações rápidas.
- Observabilidade de agente/LLM (tracing OpenTelemetry → Langfuse self-hosted).
- Frontend em Material Design (MUI) no lugar de Tailwind puro.

---

## 2. Stack tecnológica

| Camada | Tecnologia | Versão |
|---|---|---|
| Frontend | Next.js (App Router) | 15.1.0 |
| Frontend | React | 19 |
| Frontend | MUI (Material-UI) | 9.4.0 (`@mui/material`, `@mui/icons-material`, `@mui/material-nextjs`) |
| Frontend | Emotion (motor de estilo do MUI) | 11.14.x |
| Frontend | Tailwind CSS | 3.4.1 (instalado, não é mais o principal) |
| Frontend | react-markdown + remark-gfm + react-syntax-highlighter | render de markdown/código nas respostas do chat |
| Backend / Worker | ASP.NET Core / .NET | 10 |
| Orquestração de LLM | Microsoft Agent Framework (`Microsoft.Agents.AI`) | 1.15.0 |
| Abstrações de IA | `Microsoft.Extensions.AI.Abstractions` | 10.8.0 |
| LLM / Embeddings | Ollama, via `OllamaSharp` | 5.4.27 |
| LLM / Embeddings | AWS Bedrock, via `AWSSDK.Extensions.Bedrock.MEAI` | 4.0.101.6 |
| Ferramentas externas | MCP (Model Context Protocol), via `ModelContextProtocol.Core` | 2.2.0 |
| Banco relacional | PostgreSQL | 16 (app), 17 (Langfuse) |
| ORM | Entity Framework Core + Npgsql | 10.0.10 / 10.0.3 |
| Banco vetorial | Weaviate, via `Microsoft.Extensions.VectorData` + `Weaviate.Client.VectorData` | Weaviate 1.39.2, client 1.2.0, abstractions 10.0.1 |
| Armazenamento de arquivos | MinIO | — |
| Mensageria / eventos | RabbitMQ (via *bucket notifications* nativas do MinIO) | `RabbitMQ.Client` 7.2.2 |
| Hash de senha / client secret | Argon2id, via `Konscious.Security.Cryptography.Argon2` | 1.3.1 |
| Criptografia de segredos MCP | ASP.NET Core Data Protection API | — |
| Auth | JWT bearer (`Microsoft.AspNetCore.Authentication.JwtBearer` + `System.IdentityModel.Tokens.Jwt`) | 10.0.11 / 8.19.2 |
| Extração de texto | PdfPig (PDF), `DocumentFormat.OpenXml` (DOCX), leitura direta (texto/markdown) | 0.1.16 / 3.5.1 |
| Observabilidade | OpenTelemetry .NET SDK → OTLP/HTTP → Langfuse self-hosted | 1.18.x |
| Infra local | Docker Compose | — |

---

## 3. Arquitetura

### 3.1 Backend — camadas DDD-ish

Cinco projetos .NET, com dependências apontando sempre para dentro: `Api`/`Worker` → `Infrastructure` + `Application` → `Domain`. `Infrastructure` e `Application` nunca se referenciam entre si — as duas só dependem de `Domain`, que não tem nenhuma dependência de infraestrutura concreta (só `Microsoft.Extensions.AI.Abstractions`, que é puramente tipos/interfaces).

- **`OpenChatAgents.Domain`** — o núcleo. Entidades, POCOs de configuração (`AppOptions`), interfaces de repositório, interfaces de infraestrutura ("portas": `IChatAgentFactory`, `IEmbeddingClientFactory`, `IObjectStore`, `IPasswordHasher`, `ITextExtractor`, `ISecretProtector`, `IMcpToolFactory`, `IBuiltInToolProvider`, `IKbVectorStore`), e serviços de domínio puros (`ModerationService`, `ChunkingService`) sem nenhuma dependência externa.
- **`OpenChatAgents.Application`** — os casos de uso. Um serviço por área de negócio (`AgentService`, `SessionService`, `ChatService`, `AuthService`, `UserService`, `KnowledgeBaseService`, `KbRetrievalService`, `KbIngestionService`, `McpServerService`, `ConsumerApplicationService`, `SkillService`, `SkillSourceService`; `SkillMarkdown` é o leitor/escritor puro de SKILL.md), os DTOs de contrato da API (`Dtos/`, sempre com o trio `*Create`/`*Update`/`*Response` + `*ListResponse`), e `ApiException` (erro de negócio com status HTTP associado). Depende só de `Domain`.
- **`OpenChatAgents.Infrastructure`** — as implementações concretas de cada porta do `Domain`: EF Core (`Data/`, `Persistence/`), Weaviate (`VectorStore/`), MinIO (`Storage/`), RabbitMQ (`Messaging/`), Argon2 (`Security/Argon2PasswordHasher`), Data Protection (`Security/DataProtectionSecretProtector`), Ollama/Bedrock (`Agents/ChatAgentFactory`, que também resolve tools de MCP e de sub-agentes), MCP externo (`Mcp/McpToolFactory`), ferramentas embutidas (`BuiltInTools/`: `FilesystemToolProvider`, `DateTimeToolProvider`, `SkillCreatorToolProvider`), busca de skills no GitHub (`Skills/GitHubSkillFetcher`), extração de texto (`Ingestion/TextExtractor`), e o wiring do OpenTelemetry (`Telemetry/TelemetryExtensions`).
- **`OpenChatAgents.Api`** — Controllers + `Program.cs`. É o *composition root*: o único lugar que liga interface do `Domain` → implementação do `Infrastructure` via injeção de dependência.
- **`OpenChatAgents.Worker`** — um único `BackgroundService` (`KbIngestionBackgroundService`) que consome RabbitMQ e delega para `KbIngestionService` (Application); mais seu próprio `Program.cs`/DI.

Regra prática: mexer numa entidade, interface de repositório ou porta de infra → sempre em `Domain`. Mexer em como algo é persistido ou em qual SDK é chamado → `Infrastructure`. Mexer na orquestração de um caso de uso → `Application`. Os cinco projetos precisam ser rebuildados/redeployados juntos sempre que qualquer um muda — não há versionamento independente entre camadas.

**Cuidado com lifetime de DI**: `IChatAgentFactory`/`IMcpToolFactory` são registrados como `Scoped` (não `Singleton`), de propósito — eles dependem, transitivamente, de `IBuiltInToolProvider` implementações `Scoped` (`SkillCreatorToolProvider` → `ISkillRepository` → `AppDbContext`). Registrar qualquer coisa na cadeia `ChatAgentFactory`/`McpToolFactory` como `Singleton` de novo captura um `AppDbContext` pra sempre — um bug real que já aconteceu nesse projeto ao adicionar o criador de skills.

### 3.2 Frontend

Next.js App Router, cada página monta sua própria composição (`AuthGuard` + `Drawer`/nav + conteúdo) — não existe um layout compartilhado único; o padrão se repete por página em vez de uma abstração de layout genérica.

```
frontend/src/
├── app/
│   ├── page.tsx                          Dashboard (tela inicial, "/")
│   ├── chat/page.tsx                     Chat (sidebar de agentes/conversas + janela de chat)
│   ├── login/page.tsx
│   ├── knowledge-bases/page.tsx          CRUD de KBs + upload/status de documentos
│   ├── mcp-servers/page.tsx              CRUD de servidores MCP (externos + embutidos, com badge)
│   ├── skills/page.tsx                   CRUD de skills, com preview markdown
│   ├── admin/users/page.tsx              CRUD de usuários (admin only)
│   ├── admin/consumer-applications/page.tsx  CRUD de aplicações consumidoras (admin only)
│   └── layout.tsx                        AppRouterCacheProvider + ThemeProvider + CssBaseline
├── components/
│   ├── agent/          AgentForm, AgentModal, AgentMultiSelect (sub-agentes)
│   ├── auth/            AuthGuard (contexto de usuário logado + guard de rota), ChangePasswordModal
│   ├── chat/              ChatWindow, ChatInput (anexo de imagem), MessageBubble (AuthenticatedImage), SessionSidebar
│   ├── knowledge-base/     KnowledgeBaseForm/Modal, KbMultiSelect, KbDetailPanel
│   ├── mcp-server/           McpServerForm/Modal, McpServerMultiSelect
│   ├── skill/                   SkillForm (editor markdown com preview), SkillModal, SkillMultiSelect
│   └── session/                    NewSessionModal
├── services/api.ts        cliente HTTP único: um objeto por recurso (`agentApi`, `knowledgeBaseApi`,
│                           `mcpServerApi`, `skillApi`, `consumerApplicationApi`, `sessionApi`, `chatApi`,
│                           `userApi`, `authApi`); exporta `BASE_URL`/`API`/`authHeaders` para fetches
│                           autenticados fora do helper padrão (ex.: imagem do chat)
├── types/index.ts          tipos TS espelhando o contrato JSON (snake_case) do backend
└── theme.ts                 tema MUI (Material Design 3)
```

---

## 4. Estrutura de pastas (árvore completa)

```
open-chat-agents-dotnet/
├── README.md                 quickstart, tabela de stack, referência de API, variáveis de ambiente
├── CLAUDE.md                  guia operacional para trabalhar no repo (comandos, gotchas)
├── spec.md                     este documento
├── docker-compose.yml           orquestração completa (app + Langfuse)
├── backend/
│   ├── Dockerfile                imagem da Api
│   ├── Dockerfile.worker          imagem do Worker
│   ├── OpenChatAgents.slnx
│   └── src/
│       ├── OpenChatAgents.Domain/
│       │   ├── Models/            Agent, AgentKnowledgeBase, AgentMcpServer, AgentSkill, AgentSubAgent,
│       │   │                      ConsumerApplication, KbChunkRef, KbDocument, KbDocumentStatus,
│       │   │                      KnowledgeBase, LlmProvider, McpAuthType, McpServer, McpServerKind,
│       │   │                      Message, MessageRole, Session, Skill, User
│       │   ├── Options/           AppOptions (+ Jwt/Minio/RabbitMq/Weaviate/Argon2/Aws/Telemetry/Filesystem)
│       │   ├── Repositories/      IAgentRepository, IConsumerApplicationRepository, IKbDocumentRepository,
│       │   │                      IKnowledgeBaseRepository, IMcpServerRepository, IMessageRepository,
│       │   │                      ISessionRepository, ISkillRepository, IUserRepository
│       │   ├── Abstractions/      IChatAgentFactory, IEmbeddingClientFactory, IMcpToolFactory,
│       │   │                      IBuiltInToolProvider, IObjectStore, IPasswordHasher, ISecretProtector,
│       │   │                      ITextExtractor
│       │   ├── VectorStore/       IKbVectorStore (+ KbChunkRecord/KbSearchResult)
│       │   ├── Services/          ChunkingService, ModerationService
│       │   └── Telemetry/         AppActivitySource
│       ├── OpenChatAgents.Application/
│       │   ├── Dtos/              AgentDtos, AuthDtos, ChatDtos, ConsumerApplicationDtos,
│       │   │                      KnowledgeBaseDtos, McpServerDtos, SessionDtos, SkillDtos, UserDtos
│       │   ├── Exceptions/        ApiException
│       │   └── Services/          AgentService, AuthService, ChatService, ConsumerApplicationService,
│       │                          KbIngestionService, KbRetrievalService, KnowledgeBaseService,
│       │                          McpServerService, SessionService, SkillService, UserService
│       ├── OpenChatAgents.Infrastructure/
│       │   ├── Data/              AppDbContext
│       │   ├── Migrations/        InitialCreate, AddKbAndAuth, AddMcpServersAndConsumerApplications,
│       │   │                      AddSkillsSubAgentsBuiltInToolsAndChatImages
│       │   ├── Persistence/       AgentRepository, ConsumerApplicationRepository, KbDocumentRepository,
│       │   │                      KnowledgeBaseRepository, McpServerRepository, MessageRepository,
│       │   │                      SessionRepository, SkillRepository, UserRepository
│       │   ├── Agents/            BedrockModelCatalog, ChatAgentFactory, EmbeddingClientFactory
│       │   ├── Mcp/               McpToolFactory (servidores externos + despacha para BuiltInTools)
│       │   ├── BuiltInTools/      FilesystemToolProvider, DateTimeToolProvider, SkillCreatorToolProvider
│       │   ├── Security/          Argon2PasswordHasher, DataProtectionSecretProtector
│       │   ├── Storage/           MinioObjectStore
│       │   ├── Messaging/         MinioEventNotification, RabbitMqConnectionFactory
│       │   ├── VectorStore/       KbVectorStore
│       │   ├── Ingestion/         TextExtractor
│       │   └── Telemetry/         TelemetryExtensions
│       ├── OpenChatAgents.Api/
│       │   ├── Controllers/       AgentsController, AuthController, ChatController,
│       │   │                      ConsumerApplicationsController, KnowledgeBasesController,
│       │   │                      McpServersController, ModelsController, SessionsController,
│       │   │                      SkillsController, UsersController
│       │   └── Program.cs
│       └── OpenChatAgents.Worker/
│           ├── KbIngestionBackgroundService.cs
│           └── Program.cs
└── frontend/
    ├── Dockerfile
    └── src/                    ver árvore na seção 3.2
```

---

## 5. Modelo de dados

Tabelas Postgres (snake_case), todas com `Id`/PK `Guid`, timestamps em `timestamp with time zone`:

| Tabela | Campos principais | Relacionamentos |
|---|---|---|
| `users` | `Username` (único), `PasswordHash` (Argon2id), `IsAdmin`, `MustChangePassword`, `CreatedByUserId` | auto-referência (quem cadastrou) |
| `agents` | `Name` (único), `Provider` (`ollama`/`bedrock`), `LlmModel`, `Temperature`, `MaxTokens`, `SystemPrompt`, `CreatedByUserId` | N:N com `knowledge_bases` (via `agent_knowledge_bases`), `mcp_servers` (via `agent_mcp_servers`), `skills` (via `agent_skills`) e consigo mesmo (via `agent_sub_agents`, orquestração); 1:N com `sessions` |
| `sessions` | `Title`, `AgentId` (nulável) | N:1 com `agents`; 1:N com `messages`. **Sem dono** — sessões são públicas para qualquer usuário autenticado |
| `messages` | `SessionId`, `Role` (`user`/`assistant`), `Content`, `ImageObjectKey`/`ImageContentType` (nuláveis — imagem anexada, guardada no MinIO) | N:1 com `sessions`, cascade delete |
| `knowledge_bases` | `Name` (único), `Description`, `ChunkSize`, `ChunkOverlap`, `EmbeddingProvider`, `EmbeddingModel`, `EmbeddingDimensions`, `CreatedByUserId` | N:N com `agents`; 1:N com `kb_documents` |
| `kb_documents` | `KnowledgeBaseId`, `FileName`, `ContentType`, `SizeBytes`, `ObjectKey` (caminho no MinIO), `Status` (`uploaded`→`processing`→`completed`/`failed`), `ErrorMessage`, `ChunkCount`, `ProcessedAt` | N:1 com `knowledge_bases`, cascade; 1:N com `kb_chunk_refs` |
| `kb_chunk_refs` | `KbDocumentId`, `ChunkIndex`, `CharStart`, `CharEnd` | referência aos vetores gravados no Weaviate (o conteúdo do chunk em si vive só no Weaviate, não aqui) |
| `agent_knowledge_bases` | PK composta `(AgentId, KnowledgeBaseId)` | tabela de junção, cascade nos dois lados |
| `mcp_servers` | `Name` (único), `Description`, `Kind` (`external`/`built-in`), `Url` (nulável — só `external`), `AuthType` (`none`/`bearer-token`/`header`), `AuthHeaderName`, `Secret` (**ciphertext**, Data Protection), `BuiltInKey` (nulável — só `built-in`: `filesystem`/`datetime`/`skill-creator`), `CreatedByUserId` | N:N com `agents` |
| `agent_mcp_servers` | PK composta `(AgentId, McpServerId)` | tabela de junção, cascade nos dois lados |
| `consumer_applications` | `Name`, `ClientId` (único, prefixo `oca_`), `ClientSecretHash` (Argon2id), `IsActive`, `CreatedByUserId` | sem tabela de junção — client credentials dão acesso geral, igual um usuário |
| `skills` | `Name` (único), `Description`, `Content` (markdown), `SourceUrl` (nulo se criada localmente), `IsImported` (default `false`), `CreatedByUserId` | N:N com `agents` (via `agent_skills`) |
| `messages` | … `UsedSkillNames` (`text[]`, nomes das skills invocadas no turno; cópia, sem FK) | — |
| `skill_sources` | `Name`, `RepoUrl` (único), `CreatedByUserId` | repositórios do GitHub cadastrados por admins para o catálogo de skills |
| `agent_skills` | PK composta `(AgentId, SkillId)` | tabela de junção, cascade nos dois lados |
| `agent_sub_agents` | PK composta `(AgentId, SubAgentId)` | auto-referência N:N em `agents` — `AgentId`→cascade, `SubAgentId`→**restrict** (evita ambiguidade de múltiplos caminhos de cascade); não há checagem de ciclo no banco, a proteção contra recursão é em runtime (ver seção 7.8) |

Cada Knowledge Base tem sua **própria coleção Weaviate**, nomeada `Kb_{kbId:N}`, criada dinamicamente porque cada KB pode usar um modelo de embedding diferente (dimensionalidade diferente).

---

## 6. API — referência de endpoints

Base: `/api/v1`. Todos exigem `Authorization: Bearer <token>` exceto os marcados **público**.

| Método | Rota | Descrição | Acesso |
|---|---|---|---|
| `POST` | `/auth/login` | Login usuário/senha → JWT | público |
| `POST` | `/auth/token` | Client-credentials (`client_id`+`client_secret`) → JWT | público |
| `POST` | `/auth/change-password` | Troca a própria senha | autenticado |
| `GET` | `/auth/me` | Usuário autenticado atual | autenticado |
| `POST GET PUT DELETE` | `/agents` | CRUD de agentes (inclui `knowledge_base_ids`/`mcp_server_ids`/`skill_ids`/`sub_agent_ids`) | autenticado |
| `POST GET DELETE` | `/sessions` | CRUD de sessões de conversa | autenticado |
| `POST` | `/chat/stream` | Envia mensagem (SSE: `user_message`\|`chunk`\|`done`; aceita `image_base64`/`image_content_type` opcionais) | autenticado |
| `POST` | `/chat/agui` | Mesmo turno do `/chat/stream`, mas como eventos **AG-UI** (SSE só com linhas `data:`); corpo `RunAgentInput` em camelCase (`threadId` = id da sessão) | autenticado |
| `GET` | `/chat/{sessionId}/history` | Histórico da sessão | autenticado |
| `GET` | `/chat/{sessionId}/messages/{messageId}/image` | Bytes da imagem anexada a uma mensagem | autenticado |
| `GET` | `/lab-assets/{**key}` | Imagem pública do laboratório de mocks (somente objetos sob `lab/` do bucket; chave `[a-z0-9_-]` com `/` simples e extensão jpg/jpeg/png/webp; qualquer outra chave → 404 sem consultar o armazenamento) | **anônimo** (`<img>` não envia `Authorization`) |
| `GET` | `/models/ollama` \| `/models/bedrock` | Modelos disponíveis por provider | autenticado |
| `POST GET DELETE` | `/knowledge-bases` | CRUD de KBs | autenticado |
| `POST` | `/knowledge-bases/{id}/documents` | Upload de documento (multipart) | autenticado |
| `GET` | `/knowledge-bases/{id}/documents` | Status dos documentos da KB | autenticado |
| `POST GET PUT DELETE` | `/mcp-servers` | CRUD de servidores MCP (linhas `kind=built-in` recusam `PUT`/`DELETE`) | autenticado |
| `POST GET PUT DELETE` | `/skills` | CRUD de skills | autenticado |
| `GET` | `/skills/{id}/download` | Baixa a skill como `SKILL.md` (frontmatter `name`/`description` + corpo) | autenticado |
| `POST` | `/skills/import/preview` | Busca um `SKILL.md` do GitHub (`{url}`) e devolve nome/descrição/conteúdo/origem sem gravar nada | autenticado |
| `POST` | `/skills/import` | Importa (`{url, name?}`): busca de novo no servidor, cria a skill com `IsImported=true` e `SourceUrl` | autenticado |
| `POST` | `/chat/stream` · `/chat/agui` | Aceitam skills do turno: `skill_ids` (corpo) / `forwardedProps.skillIds` (AG-UI); máx. 3, ids validados antes do stream (404 inexistente, 400 limite/malformado) | autenticado |
| `GET` | `/skill-sources` | Lista as fontes do catálogo | autenticado |
| `POST DELETE` | `/skill-sources` | Cadastra / remove uma fonte (`{repo_url, name?}`) | **admin** |
| `GET` | `/skill-sources/{id}/skills` | Lista as skills válidas da fonte (`outdated=true` quando serve cache por limite do GitHub) | autenticado |
| `POST GET DELETE` | `/users` | CRUD de usuários | **admin** |
| `POST GET DELETE` | `/consumer-applications` | CRUD de aplicações consumidoras (secret só aparece na criação) | **admin** |
| `GET` | `/health` | Healthcheck | público |

---

## 7. Funcionalidades em detalhe

### 7.1 Chat com RAG

`ChatController.Stream` → `ChatService.StreamMessageAsync` (Application): persiste a mensagem do usuário → roda `ModerationService` (filtro de profanidade, Domain) → se o agente tem KBs associadas, `KbRetrievalService` gera embedding da pergunta e busca os chunks mais relevantes em cada coleção Weaviate, injetando o resultado como mensagem de sistema → `IChatAgentFactory.StreamAsync` (Microsoft Agent Framework) faz o streaming via SSE, persistindo a resposta completa no fim.

### 7.2 Ingestão de KB (orientada a eventos)

Upload só grava o arquivo no MinIO e cria o registro `KbDocument` (status `uploaded`) — não publica nada. O MinIO dispara uma *bucket notification* AMQP nativa direto pro RabbitMQ. O `KbIngestionBackgroundService` (Worker) é um adaptador fino: só decodifica a notificação e delega pro `KbIngestionService` (Application), que extrai texto → faz chunking → gera embeddings → grava no Weaviate → atualiza status.

### 7.3 Ferramentas MCP nos agentes

Um `McpServer` tem URL + tipo de autenticação (`none`, `bearer-token` ou `header` customizado) + segredo (criptografado em repouso via ASP.NET Core Data Protection — precisa ser recuperável, ao contrário de senha). A conexão MCP **não é cacheada como singleton**: a cada turno de chat, `ChatAgentFactory.StreamAsync` monta uma sessão MCP nova (`IMcpToolFactory.CreateSessionAsync`) para os servidores do agente, resolve as tools (`McpClientTool`, que já herda de `AIFunction`/`AITool`), injeta em `ChatOptions.Tools`, e só descarta a conexão depois do streaming terminar (a invocação de uma tool acontece durante o streaming, então a conexão precisa ficar viva até lá). Falha em um servidor específico não derruba o chat — só aquele servidor fica sem tools naquela conversa (log de warning).

### 7.4 Consumo remoto via API (client credentials)

Um admin cadastra uma `ConsumerApplication` (só o nome) e recebe, uma única vez, um `client_id`/`client_secret` gerados aleatoriamente (o secret é hasheado com Argon2id e nunca mais retornado). A aplicação externa troca essas credenciais em `POST /auth/token` por um JWT (mesma chave de assinatura, mesmas claims `sub`/`token_use`, expiração igual à de usuário) e usa esse token exatamente como um usuário logado usaria — os endpoints de chat/sessão não precisaram de nenhuma mudança de autorização, porque agentes/KBs/sessões já eram públicos para qualquer principal autenticado.

### 7.5 Dashboard inicial

`/` é a tela inicial: mensagem de boas-vindas, contagem de agentes/KBs/conversas/servidores MCP, ações rápidas (nova conversa, novo agente, nova KB, novo servidor MCP — os três últimos abrem os modais existentes direto na própria tela), e lista das conversas recentes (que levam para `/chat?session=<id>`). O chat em si vive em `/chat`.

### 7.6 Ferramentas MCP embutidas (built-in)

Além de servidores MCP externos, o backend traz três ferramentas nativas, semeadas no startup (`McpServerService.EnsureBuiltInServersAsync`, upsert idempotente por `BuiltInKey`) como linhas `McpServer` com `Kind=BuiltIn` — aparecem na mesma tela "Servidores MCP", no mesmo multi-select do agente, com um badge "embutido", mas sem os botões de editar/excluir (o `McpServerService` recusa `Update`/`Delete` nessas linhas com `ApiException.Conflict`). Motivo de serem funções nativas e não um servidor MCP real: o SDK oficial (`ModelContextProtocol.AspNetCore`) ainda não suporta múltiplas rotas MCP independentes na mesma app, e tem um bug aberto de DI com escopo não confiável no modo HTTP — então cada ferramenta embutida implementa `IBuiltInToolProvider` (`Domain/Abstractions`) e expõe suas `AITool`s via `AIFunctionFactory.Create`, resolvidas em processo por `McpToolFactory` quando `Kind=BuiltIn`, sem nenhuma conexão de rede:

- **`filesystem`** (`FilesystemToolProvider`, Infrastructure): ler, listar, escrever e apagar arquivos dentro de uma única pasta-raiz sandboxed (`AppOptions.Filesystem.RootPath`, volume `agent_filesystem` no Compose). Toda operação resolve o caminho contra a raiz via `Path.GetFullPath` + checagem de prefixo — qualquer tentativa de escapar (`../../etc/passwd`, caminho absoluto) é rejeitada. Leitura **e** escrita habilitadas (decisão explícita do usuário, não é somente-leitura).
- **`datetime`** (`DateTimeToolProvider`, Infrastructure): hora atual por fuso horário, conversão entre fusos, listagem de fusos disponíveis — via `TimeZoneInfo`, sem estado nem I/O.
- **`skill-creator`** (`SkillCreatorToolProvider`, Infrastructure): expõe um tool `CreateSkillAsync(name, description, content)` que a LLM aciona quando o usuário pede para criar uma skill pelo próprio chat; grava a skill com `CreatedByUserId` do usuário da conversa (via `BuiltInToolContext(UserId)`, passado pelo `ChatAgentFactory` a cada turno).

### 7.7 Skills

Uma `Skill` é uma entidade pública (como KB/Agente): `Name` (único), `Description`, `Content` em markdown, dono (`CreatedByUserId`). Criável de duas formas — pelo editor em `/skills` (campo de texto + preview lado a lado via `ReactMarkdown`/`remark-gfm`, mesma lib já usada no chat) ou pelo chat, através da ferramenta embutida `skill-creator` (7.6). Uma skill anexada a um agente (`AgentSkill`, N:N) é **injetada direto no `Instructions`/system prompt** do agente a cada turno (não é busca sob demanda nem RAG) — decisão explícita do usuário, mais simples e previsível que retrieval semântico para instruções curtas e reutilizáveis.

#### Exportar, importar e catálogo

- **Exportar**: `SkillService.ExportAsync` + `SkillMarkdown.Serialize` geram um `SKILL.md` com frontmatter `name`/`description` (sempre entre aspas, para sobreviver a `:`, aspas e quebras de linha) e o conteúdo como corpo. Ida e volta (`Serialize`→`Parse`) preserva nome, descrição e conteúdo. O front baixa por `fetch` + blob (um link simples não leva o `Authorization`).
- **Importar por URL** (dois passos, sem estado): `preview` não grava nada; `import` **busca de novo** a URL no servidor (nunca confia em conteúdo enviado pelo cliente, para ninguém gravar texto arbitrário com uma origem confiável). Conflito de nome → 409 e o usuário escolhe outro nome (`name`). A skill vira `IsImported=true` com `SourceUrl` (URL raw resolvida). O preview avisa quando a pasta da skill tem outros arquivos: só o `SKILL.md` é importado, scripts/recursos não.
- **Catálogo**: um admin cadastra repositórios `https://github.com/<dono>/<repo>`; qualquer usuário navega, vê o preview e importa pelo mesmo fluxo. A listagem usa `skills/<pasta>/SKILL.md` (ou as pastas da raiz) e ignora pastas sem `SKILL.md` válido. **O catálogo começa vazio** de propósito: semear um repositório de terceiros por padrão contradiria a postura de que conteúdo importado não é confiável; o admin escolhe as fontes.
- **Segurança do fetch** (todo o tráfego de saída passa por `IRemoteSkillFetcher`/`GitHubSkillFetcher`): só `https`, porta padrão, sem userinfo, hosts `github.com` e `raw.githubusercontent.com` (`api.github.com` apenas para listagens internas); redirecionamentos são seguidos à mão (máx. 3) revalidando **cada salto** contra a lista; limite de tamanho (`MaxFileBytes`, 100 KB) aplicado durante a leitura do stream; timeout de 10 s; o token opcional do GitHub só é anexado a `api.github.com`. Limite de requisições do GitHub → erro 502 com a sugestão de configurar `AppSettings:SkillSources:GitHubToken`; listagens ficam em `IMemoryCache` (`CacheMinutes`, padrão 10) e, se o GitHub limitar/cair, a cópia antiga é servida com `outdated=true`.
- **Skill importada = instrução de terceiros no system prompt.** A UI mostra o selo "importada" e a origem em todo lugar que exibe a skill e pede **confirmação reforçada** ao salvar um agente que combine skill importada com a ferramenta de filesystem ou qualquer MCP externo (`AgentForm`). É um controle de consentimento, não uma barreira de permissão: o servidor não bloqueia a combinação (o fluxo de aplicações consumidoras quebraria).

### 7.7.1 Interface gerada (cards e tabelas no chat)

Grupo built-in `generative-ui` ("Interface gerada", opt-in por agente) com as tools `show_cards` e `show_table`. **Tool de UI = tool de dados**: o servidor (`GenerativeUiToolProvider`) valida/normaliza e devolve JSON (`{"type":"card_list"|"table",...}`) no `TOOL_CALL_RESULT`; o componente é 100% do frontend. Servidor normaliza em vez de rejeitar: limites (12 cards, 10 colunas, 50 linhas), textos truncados, linhas ajustadas às colunas, só `https` em `image_url`/`link.url` (o resto é descartado e contado em `dropped_fields`); listas/objetos podem chegar como array **ou texto JSON** (modelos pequenos mandam texto); erro estrutural (lista vazia, item sem `title`) vira **texto** `Erro: ...` para o modelo corrigir, nunca exceção.

No frontend (`components/chat/generative/`): `registry.tsx` mapeia `type` → `{schema (zod), componente}` e é **fechado**; o `ChatWindow` reconhece UI pelo conteúdo do resultado, não pelo nome da tool. JSON inválido, tipo desconhecido ou erro em texto caem no cartão `ToolActivity` (com o motivo quando o tipo é conhecido mas o schema falha). Segurança: texto sempre como nó de texto React, links só `https` com `noopener noreferrer`, imagens só `https` com `no-referrer`, escondidas se falharem. **Nesta etapa a UI é só ao vivo**: o turno (texto + UI, na ordem em que chegou) fica em memória (`turnByMessageId`) enquanto a conversa está aberta e some ao recarregar (o histórico guarda só texto). Para adicionar um tipo: schema + componente + entrada no registry + tool no provider. Medição com modelos locais (e seus resultados) em `openspec/changes/generative-ui/design.md`.

**Turno do assistente e rolagem.** Toda resposta do assistente (ao vivo, persistida ou vinda do histórico) é desenhada por `AssistantTurn`: um avatar e uma única coluna (largura máxima 760 px) em que texto, cards, tabelas e atividade de tools aparecem na ordem em que chegaram, com o mesmo espaçamento. O texto usa sempre `AssistantMarkdown` (streaming e final iguais; estilos para tabela, títulos, citação e `hr`). O `ChatWindow` só acompanha o fim da conversa enquanto o usuário está a até 80 px dele; subir durante o streaming para o acompanhamento e mostra "Ir para o fim"; enviar uma mensagem ou trocar de sessão volta ao fim. Specs em `openspec/changes/chat-ux-polish/`.

### 7.7.2 Busca na web

Grupo built-in `web-search` ("Busca na web", opt-in por agente) com a tool `search_web(query, max_results)`. A fonte é um **SearXNG self-hosted** (container `searxng` no `docker-compose`, imagem oficial, `searxng/settings.yml` com `use_default_settings`, formatos html+json, `limiter` desligado por ser interno, segredo em `SEARXNG_SECRET`, **sem porta publicada no host**) acessado só pelo backend via a porta de Domínio `IWebSearchClient` (`SearxngWebSearchClient`, Infrastructure). O endereço vem exclusivamente de `AppSettings:WebSearch:BaseUrl` (validado na partida, nunca do modelo ou do usuário); timeout, limite de tamanho da resposta e sem redirecionamentos. O backend **não depende** do SearXNG para iniciar: se ele cair, a tool devolve `Erro: a busca na web está indisponível...` em texto.

A tool devolve **já um `card_list`** (título, trecho como `description`, domínio e `link` com `label`=domínio): só URLs `https` absolutas sem userinfo, sem duplicatas (ignora `www.` e fragmento), título ≤160 e trecho ≤300, máximo configurável (padrão 6, teto 10); título vazio vira o domínio. O frontend reconhece o `card_list` pelo conteúdo, então os cards com links reais aparecem **sem o modelo chamar `show_cards`** e sem o agente ter `generative-ui`. Motivo: medido com `llama3.2:3b`, o modelo busca mas nunca encadeia busca → `show_cards` (0/10). Os resultados são **texto externo não confiável** (a descrição da tool avisa que não são instruções); a tool só busca, não lê páginas. Cada card leva `image_url` quando o SearXNG traz uma miniatura (`thumbnail`/`img_src`, só `https`; vêm do CDN do Google, então o navegador do usuário carrega a imagem direto de lá; sem miniatura o card sai sem imagem; entre os `2 × limite` primeiros resultados, os que têm miniatura vêm na frente, porque os primeiros colocados às vezes não trazem). Limites: sem preço/disponibilidade, sem imagem de capa das páginas (`og:image`) nem proxy de imagens; modelos pequenos podem chamar a busca em perguntas factuais simples e repetir/inventar detalhes (preços, notas) no texto, que não vêm da busca; os cards são a fonte confiável.



Além de anexar a um agente, o usuário aplica skills a **uma única mensagem**: digitar `/` no início do campo abre a paleta (filtro por nome, ↑/↓, Enter/Tab escolhem, Esc fecha; selo "importada"); a skill vira um chip acima do campo (até 3). O front manda os ids em `skill_ids` (`/chat/stream`) ou `forwardedProps.skillIds` (`/chat/agui`). `SkillService.ResolveForTurnAsync` valida (dedup, máx. 3, inexistente → 404) **antes** de abrir o stream; `ChatService` injeta cada skill como `ChatRole.System` antes do histórico daquele turno (não repete skills já anexadas ao agente) e grava só os **nomes** em `messages.UsedSkillNames`, exibidos como chip "skill: nome" na bolha (`MessageResponse.skills`, sempre presente). O texto gravado da mensagem e a moderação não incluem o conteúdo da skill. Falha ao carregar a lista não bloqueia o envio. Não há confirmação extra ao aplicar uma skill importada no chat (só o selo); o aviso reforçado continua no salvamento do agente.

### 7.7.3 Laboratório de mocks MCP

Serviços independentes em `mocks/` (fora da solução do backend; `OpenChatAgents.Lab.Common` com conversão tolerante de argumentos, financiamento e envio de imagens; `OpenChatAgents.Lab.Cars`; `OpenChatAgents.Lab.Shop`; `OpenChatAgents.Lab.Tests`, 100+ testes). São MCP **de verdade** sobre HTTP (stateless, `ModelContextProtocol.AspNetCore`, uma rota `/mcp` cada) consumidos pela plataforma como qualquer servidor externo; sobem pelo perfil `lab` do Compose (`mock-cars`, `mock-shop`, sem porta no host, healthcheck por `/healthz`, SQLite em volume nomeado) e são cadastrados em Servidores MCP com `http://mock-cars:8080/mcp` e `http://mock-shop:8080/mcp`.

**Contrato: as tools devolvem dados de domínio, não UI.** O texto do resultado é um JSON com `type`: `vehicle_list`, `product_list`, `financing_simulation` ou `table` (comparação). Preço é número (o front formata em reais), imagem é uma **chave de ativo** (`cars/<slug>.jpg`, nunca URL) e atributos são pares rótulo/valor. `check_stock` devolve JSON sem `type` (não vira card). O frontend (registry em `components/chat/generative/`) reconhece pelo conteúdo, valida com zod e escolhe o visual (`VehicleCards`, `ProductCards`, `FinancingSummary`, `DataTable`). O resultado de uma tool MCP chega no AG-UI como o JSON de um `TextContent` (`{"text":"<JSON do mock>",...}`); `parseGenerativeUi` abre esse envelope (também lista de `TextContent` e `CallToolResult` com `structuredContent`/`content[].text`) sem alterar o caminho das tools nativas.

**Imagens.** Ficam nos mocks (`mocks/*/assets/`), são enviadas ao bucket da plataforma sob `lab/` na partida (idempotente, tolerante a MinIO parado: aviso e uma nova tentativa) e servidas por `GET /api/v1/lab-assets/{**key}` (anônima porque `<img>` não envia `Authorization`; regex de chave estrita, extensões jpg/jpeg/png/webp, prefixo `lab/` fixo, `nosniff`, cache público de 1 dia; qualquer outra chave → 404 sem tocar o armazenamento). O frontend monta `BASE_URL + /api/v1/lab-assets/ + chave` com a mesma regex e recusa URL externa nesses tipos.

**Parâmetros tolerantes (lição de modelos pequenos).** Todos os parâmetros são `JsonElement?` com padrão: número chega como texto (`"150.000"`, `"R$ 150.000,00"`), `"null"` vale como omitido, `limit` é limitado a 1..12, e erros voltam como texto `Erro: ...` corrigível, nunca exceção. `simulate_financing`, `compare_cars`, `get_car`, `get_product` e `check_stock` aceitam o **nome** quando identifica um único item (os ids são curtos: `car-05`, `prod-02`). A busca de produtos ignora palavras vazias e cai para "qualquer palavra" quando nenhum produto tem todas.

**Dados.** 24 carros (9 marcas, R$ 49.900 a R$ 269.900) e 36 produtos (audio, casa, celulares, cozinha, esporte, informatica, moda), semeados de forma idempotente por id (novos itens só no fim da lista). Financiamento: Price, taxa fixa de 1,49% a.m., prazo 6 a 72 (padrão 48), entrada padrão 0, resultado marcado como simulação ilustrativa.

**Limitações medidas com `llama3.2:3b`** (detalhes em `openspec/changes/mock-mcp-lab/design.md`): 11 de 11 pedidos curtos com a tool certa em sessão nova; o modelo ignora filtros que não são nomeados no pedido (ex.: "SUV" sem `body`), repete preços no texto ao lado dos cards e pode inventar números depois de um `Erro:`. Conversas longas misturando jornadas pioram a chamada de tools.

### 7.8 Orquestração multi-agente

Ao criar/editar um agente, é possível selecionar outros agentes existentes como **sub-agentes** (`AgentSubAgent`, N:N auto-referenciado em `Agent`). Em tempo de chat, `ChatAgentFactory.StreamAsync` usa o método de extensão do próprio Microsoft Agent Framework, `AIAgentExtensions.AsAIFunction(AIAgent, AIFunctionFactoryOptions?, AgentSession?)`, para expor cada sub-agente como uma `AIFunction` chamável pelo agente pai — a chamada por baixo dos panos é um `agent.RunAsync` completo do sub-agente. **Profundidade limitada a 1 nível por construção**, não por contador/guarda de ciclo: ao montar as tools do sub-agente filho, `ChatAgentFactory` resolve apenas as ferramentas MCP/embutidas do próprio filho e nunca expande `SubAgentLinks` do filho — só a chamada de streaming de nível superior olha para os sub-agentes do agente que está de fato conversando com o usuário.

### 7.9 Visão computacional no chat

O `ChatInput` permite anexar uma imagem (botão de clipe, `<input type="file" accept="image/*">`) junto de uma mensagem de texto. A imagem é convertida para base64 no navegador e enviada no corpo de `/chat/stream` (`image_base64`/`image_content_type`); no backend, `ChatService.StreamMessageAsync` decodifica, sobe o arquivo para o MinIO (`chat/{sessionId}/{messageId}/...`) e persiste a referência na mensagem (`ImageObjectKey`/`ImageContentType`) — só então monta a `ChatMessage` do turno atual como multimodal (`Contents.Add(new DataContent(bytes, contentType))`, `Microsoft.Extensions.AI`). **Somente o turno atual vai multimodal para o modelo** — imagens de turnos anteriores no histórico não são reenviadas ao LLM a cada nova mensagem, só ficam disponíveis para exibição via `GET /chat/{sessionId}/messages/{messageId}/image`. Não existe verificação de que o modelo do agente de fato suporta visão (sem API de descoberta de capacidade) — a UI sempre oferece anexar; um modelo sem suporte a visão simplesmente ignora o conteúdo de imagem. Confirmado que tanto `OllamaSharp` quanto o adapter do Bedrock repassam `DataContent` de imagem de verdade ao provider (não descartam).

### 7.10 Stream AG-UI e atividade de tools

`POST /chat/agui` roda o mesmo pipeline do `/chat/stream` (moderação, RAG, imagem, persistência, tags Langfuse — tudo em `ChatService`) e só muda o formato de saída, na borda da API. O `/chat/stream` segue idêntico (`user_message`/`chunk`/`done`) porque aplicações consumidoras remotas dependem dele.

- **Entrada**: `RunAgentInput` do protocolo AG-UI, em camelCase (lido manualmente em `ChatController.Agui`, porque o MVC usa snake_case). `threadId` = id da sessão (não é credencial: a sessão é resolvida no servidor e o histórico vem do banco, nunca do cliente). O texto é a última mensagem do usuário; imagem vai como parte `image` com `source` `data` (`value` base64 + `mimeType`).
- **Fluxo interno**: `IChatAgentFactory.StreamAsync` devolve `ChatResponseUpdate` (texto **e** tool calls); `ChatService` emite uma união tipada (`UserMessageStored`, `ModelUpdate`, `AssistantMessageStored`); `LegacyChatEventMapper` a converte para o formato antigo e `AguiChat` (Api) para AG-UI usando `AsAGUIEventStreamAsync` do pacote `AGUI.Server` (só no projeto Api).
- **Eventos emitidos**: `RUN_STARTED`, `TEXT_MESSAGE_START/CONTENT/END`, `TOOL_CALL_START/ARGS/END/RESULT` (inclui MCP externo, ferramentas embutidas e sub-agentes, que aparecem com o nome `ask_<agente>`), `RUN_FINISHED` (com `usage`) ou `RUN_ERROR` (sem `RUN_FINISHED`).
- **Eventos `CUSTOM`**: `user_message_stored` e `assistant_message_stored`, com o mesmo formato de `MessageResponse` do histórico (ids reais, `image_url`). Viajam num `DataContent` (`application/vnd.openchat.event+json`) e são mapeados por `AGUIStreamOptions.MapContent`. Um `AIContent` próprio não funciona: o conversor serializa o update no `rawEvent`. Não dependa da ordem entre `assistant_message_stored` e `TEXT_MESSAGE_END`.
- **Falhas de tool**: chegam como `TOOL_CALL_RESULT` normal; para MCP o conteúdo é o JSON do resultado com `isError: true`.
- **Raciocínio do modelo** (`TextReasoningContent`) é descartado em `ChatAgentFactory`, como sempre foi. O factory também atribui um `MessageId` por segmento de resposta, porque o update do agente vem sem ele e o conversor abriria uma mensagem por token.
- **Erros antes do stream**: sem token → 401; `threadId` que não é GUID ou corpo inválido → 400; sessão inexistente → 404 (todos antes de qualquer evento).

```bash
curl -N -X POST http://localhost:8090/api/v1/chat/agui \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"threadId":"<id-da-sessao>","runId":"run-1","messages":[{"id":"m1","role":"user","content":"Olá"}]}'
```

### 7.11 Observabilidade

OpenTelemetry .NET SDK, span raiz automático via `AddAspNetCoreInstrumentation` (só na Api) + `AddHttpClientInstrumentation`, mais um `ActivitySource` manual (`AppActivitySource`, Domain) para amarrar o pipeline de negócio (moderação, retrieval, ingestão) em torno das chamadas de modelo já auto-instrumentadas pelo Microsoft Agent Framework (`UseOpenTelemetry` em cima do `AIAgent`/`IEmbeddingGenerator`). Exportado via OTLP/HTTP para um Langfuse self-hosted completo (Postgres + ClickHouse + Redis + MinIO dedicados). `AppSettings:Telemetry:CaptureSensitiveContent` (padrão `false`) controla se o conteúdo real de prompts/respostas aparece no trace.

---

## 8. Convenções

- **Contrato JSON**: sempre `snake_case` (via `JsonNamingPolicy.SnakeCaseLower`, configurado uma vez em `Api/Program.cs`) — os tipos TypeScript espelham isso 1:1, sem camada de tradução.
- **DTOs**: trio `*Create` (campos obrigatórios, `[Required]`/`[Range]`/`[RegularExpression]`), `*Update` (todos os campos opcionais — `null` = "não mexe"), `*Response` (com `static FromEntity(...)` de fábrica) + `*ListResponse` (`{ Items, Total }`).
- **Repositórios**: interface em `Domain/Repositories`, implementação EF Core em `Infrastructure/Persistence`. Update parcial via um record `*UpdateFields` com todos os campos nulláveis. Relação N:N é sincronizada por um método privado `Sync*Async` (remove tudo e reinsere) dentro do repositório do lado "dono" (ex.: `AgentRepository.SyncMcpServersAsync`, `SyncSkillsAsync`, `SyncSubAgentsAsync`).
- **Tabelas**: nome plural snake_case (`ToTable("agent_mcp_servers")`), índice único via `HasIndex(...).IsUnique()`, timestamps com `HasDefaultValueSql("now()")`, FK para `CreatedByUserId` com `DeleteBehavior.SetNull` (exceto `knowledge_bases`, que usa `Restrict`). Relação N:N auto-referenciada (`agent_sub_agents`) usa `DeleteBehavior.Cascade` num lado (`AgentId`) e `DeleteBehavior.Restrict` no outro (`SubAgentId`) — necessário porque EF Core recusa múltiplos caminhos de cascade ambíguos numa self-reference.
- **Ferramentas embutidas**: cada ferramenta nativa (filesystem, datetime, skill-creator) implementa `IBuiltInToolProvider` (`Domain/Abstractions`, uma classe por ferramenta em `Infrastructure/BuiltInTools/`), identificada por uma `Key` string que casa com `McpServer.BuiltInKey`. Resolvidas via `IEnumerable<IBuiltInToolProvider>` injetado no `McpToolFactory`; **nunca** registrar como `Singleton` uma implementação que dependa (mesmo transitivamente) de um repositório/`AppDbContext` — ver gotcha de DI abaixo.
- **Gotcha de DI (Scoped vs Singleton)**: `ChatAgentFactory` e `McpToolFactory` precisam ser `AddScoped`, nunca `AddSingleton` — `SkillCreatorToolProvider` (um dos `IBuiltInToolProvider`) é `Scoped` porque depende de `ISkillRepository`→`AppDbContext`, e um singleton que capturasse essa cadeia prenderia a mesma instância de `AppDbContext` para sempre (bug real encontrado e corrigido nesta sessão). `FilesystemToolProvider`/`DateTimeToolProvider`, sem estado, seguem `AddSingleton` normalmente.
- **Erros de negócio**: `ApiException` (Application) com um `HttpStatusCode` associado (`NotFound`/`Conflict`/`BadGateway`/`Unauthorized`/`Forbidden`), capturado pelo `UseExceptionHandler` global em `Api/Program.cs`.
- **Segredos**: senha e client secret → hash Argon2id (`IPasswordHasher`, one-way). Segredo de servidor MCP → criptografado reversível (`ISecretProtector`/Data Protection), porque precisa ser lido de volta para autenticar no MCP.
- **Frontend**: cada página App Router monta sua própria composição de `AuthGuard` + navegação — não existe layout compartilhado. Multi-select "pill"/chip usa `Autocomplete multiple` do MUI com `renderValue` customizado (`KbMultiSelect`, `McpServerMultiSelect` seguem o mesmo padrão exato). `Paper` com elevação é o "card" idiomático do projeto — `Card`/`CardContent` do MUI não são usados em lugar nenhum.
- **Migrations**: sempre via `dotnet ef migrations add <Name> --project src/OpenChatAgents.Infrastructure/... --startup-project src/OpenChatAgents.Api/...` (comando completo no CLAUDE.md); aplicadas automaticamente no startup, nunca manualmente.

---

## 9. Infraestrutura / Docker Compose

| Serviço | Porta host | Papel |
|---|---|---|
| `postgres` | `5432` | Banco relacional da aplicação |
| `weaviate` | `8085` (REST), `50051` (gRPC) | Banco vetorial |
| `minio` | `9000` (S3), `9001` (console) | Armazenamento de documentos das KBs |
| `rabbitmq` | `5672` (AMQP), `15672` (management) | Fila de ingestão |
| `minio-init` | — | Container one-shot: cria bucket + configura *bucket notification* AMQP |
| `backend` | `8090` | Api (ASP.NET Core); volume `dataprotection_keys:/keys` para persistir a chave de criptografia dos segredos MCP entre restarts; volume `agent_filesystem:/agent-files` (`AppSettings__Filesystem__RootPath=/agent-files`) — raiz sandbox da ferramenta embutida `filesystem` |
| `worker` | — | Worker de ingestão de KB |
| `frontend` | `3000` | Next.js |
| `langfuse-postgres` | `5433` | Postgres dedicado do Langfuse |
| `langfuse-clickhouse` | `8123`, `9010` | Analytics store do Langfuse |
| `langfuse-redis` | `6379` | Fila interna do Langfuse |
| `langfuse-minio` | `9090`, `9091` | Blob storage do Langfuse |
| `langfuse-worker` | `3030` | Processamento assíncrono do Langfuse |
| `langfuse-web` | `3001` | UI + API pública do Langfuse |

Ollama roda no **host** (`host.docker.internal:11434`), não em container. Portas foram deliberadamente movidas dos defaults comuns para não colidir com outros serviços já rodando na máquina de desenvolvimento (Portainer em `8000`, WordPress em `8080`).

---

## 10. Limitações / decisões assumidas conhecidas

- Agentes, KBs, sessões e servidores MCP são **públicos** para qualquer principal autenticado (usuário ou aplicação consumidora) — não há escopo por usuário nem por aplicação cliente.
- Aplicações consumidoras têm acesso igual ao de um usuário comum (não-admin); não conseguem gerenciar usuários nem outras aplicações consumidoras.
- A conexão com servidores MCP é refeita a cada turno de chat (sem cache de conexão entre requisições) — favorece correção sobre performance, já que a documentação oficial do SDK MCP não confirma reuso seguro de conexão entre requisições concorrentes.
- Ferramentas embutidas (filesystem/datetime/skill-creator) são funções nativas no mesmo processo, não um servidor MCP real falando o protocolo — limitação conhecida do SDK oficial (`ModelContextProtocol.AspNetCore`) para múltiplas rotas MCP numa mesma app; do ponto de vista do usuário/UI são indistinguíveis de um servidor externo (mesma tela, mesmo multi-select).
- Orquestração multi-agente é limitada a **1 nível de profundidade** por construção (um sub-agente nunca expande seus próprios sub-agentes) — não há suporte a cadeias de orquestração mais profundas.
- Skills importadas não são ressincronizadas: se o original no GitHub mudar, a cópia local fica como foi importada. Não há suporte a scripts/recursos agrupados com a skill, nem a hosts além do GitHub.
- Skills injetadas num agente entram inteiras no system prompt a cada turno — sem busca semântica/RAG sobre o conteúdo da skill, sem limite de tamanho aplicado, e sem cache: várias skills grandes num mesmo agente aumentam o prompt (e o custo) de todo turno.
- Imagens de mensagens antigas não são reenviadas ao modelo em turnos subsequentes (só ficam disponíveis para exibição) — o modelo não "lembra" de imagens de turnos anteriores da mesma conversa.
- Não há verificação de que o modelo do agente suporta visão computacional antes de permitir anexar imagem — depende do modelo ignorar graciosamente conteúdo multimodal que não suporta.
- Atividade de tools (e qualquer parte além do texto) é só ao vivo no stream AG-UI: ao reabrir uma conversa o histórico mostra apenas o texto persistido.
- Modelos pequenos do Ollama se perdem com muitas tools no mesmo agente (observado com `qwen3-vl:8b`: com ferramenta embutida + MCP + sub-agente juntos, respondeu vazio sem chamar nenhuma; isolados, todos funcionaram).
- Sem projeto de testes automatizados ainda.
- `npm run lint` pede setup interativo de ESLint (lacuna pré-existente do projeto) — `npm run build` já roda type-check + lint internamente e é o que se usa para validar.
