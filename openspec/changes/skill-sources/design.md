# Design

## Context

Skills are a public entity (`Skill`: unique `Name`, `Description`, markdown `Content`, `CreatedByUserId`) created through the editor or the `skill-creator` built-in tool, and injected whole into an agent's system prompt (`ChatAgentFactory.BuildInstructions`). The backend follows Domain/Application/Infrastructure layering with strict inward dependencies: outbound HTTP belongs behind a Domain port implemented in Infrastructure. Admin-only endpoints use `[Authorize(Roles = "Admin")]`. Migrations are generated with `dotnet ef`. See proposal.md for motivation and the specs for requirements.

## Goals / Non-Goals

**Goals:**
- One shared `SKILL.md` parse/serialize contract used by export, import, and catalog.
- All outbound fetching goes through a single allowlisted, size-limited, redirect-controlled path.
- Provenance (source URL, imported flag) is stored on the skill so the UI and warnings never depend on heuristics.

**Non-Goals:**
- Executing bundled scripts or supporting skill assets.
- Re-syncing an imported skill when upstream changes.
- Non-GitHub hosts or a custom registry protocol.
- Client-side fetching (the browser never calls GitHub directly).

## Decisions

**1. Server-side fetch, not browser-side.** The server fetches and parses; the frontend only calls our API. Alternative: browser `fetch` to `raw.githubusercontent.com` (CORS allows it). Rejected because the allowlist, size limit, caching, and the optional token must live in one trusted place, and the frontend would otherwise need its own parser.

**2. Domain port `IRemoteSkillFetcher`, GitHub implementation in Infrastructure.** Application depends only on the port (`FetchSkillFileAsync(url)`, `ListSkillsAsync(sourceUrl)`). The implementation owns the host allowlist, URL normalization (blob to raw), `HttpClient` with redirects handled manually (each hop re-checked against the allowlist), a response size cap, and a timeout. Alternative: put `HttpClient` in the service. Rejected to keep Application free of infrastructure and keep SSRF defenses testable in one class.

**3. `SKILL.md` parsing lives in Application as a pure helper.** `SkillMarkdown.Parse/Serialize` has no I/O. Frontmatter is parsed with a small YAML-subset reader or a YAML library; serialization always quotes the description so special characters round-trip (spec: round trip). Alternative: Domain service. Domain is reserved for entities, ports, and pure rules, but this is format handling used by use cases, so Application fits.

**4. Provenance as columns on `skills`.** Add `SourceUrl` (nullable string) and `IsImported` (bool, default false). Alternative: a separate `skill_sources_log` table. Rejected as extra joins for two scalar facts. `IsImported` is stored (not derived from `SourceUrl`) so a future "fork/edit detaches provenance" rule stays possible without a schema change.

**5. New entity `SkillSource` (`Id`, `Name`, `RepoUrl` unique, `CreatedByUserId`, `CreatedAt`).** Catalog listing resolves `skills/<name>/SKILL.md` paths through the GitHub contents API for the repo, then fetches each listed file's frontmatter. Layout is assumed to be one folder per skill containing `SKILL.md`; the exact folder convention is confirmed during implementation and made a per-source optional `SkillsPath` field if sources differ.

**6. Listing cache via `IMemoryCache` with a short TTL (a few minutes) plus a stale copy kept longer.** On a rate-limit response the stale copy is returned flagged as outdated. A GitHub token comes from `AppOptions` (optional) and is sent as a bearer header only to `api.github.com`. Alternative: persist listings in the database. Rejected for now; the app is single-instance in Compose and a cache miss after restart is cheap.

**7. Import is two-step and stateless.** `preview` returns the parsed payload and a normalized source URL; `import` re-fetches by URL rather than trusting client-submitted content, so what is persisted is always what the server fetched. Alternative: accept the previewed body in the confirm call. Rejected because a client could then store arbitrary content labeled with a trusted source URL.

**8. Risk warning is enforced in the UI on agent save, informed by the API.** `AgentResponse`/skill summaries expose `is_imported`; `AgentForm` computes "imported skill + filesystem built-in or external MCP" and requires confirmation. The server does not block the combination; it is a user-consent control, not a permission boundary. Alternative: server-side rejection. Rejected because the agent is legitimately configurable and the consumer-app flow would break.

**9. Export endpoint returns `text/markdown` with `Content-Disposition: attachment; filename="SKILL.md"`.** The frontend downloads through an authenticated `fetch` and blob URL, as already done for chat images, since a plain link cannot carry the Authorization header.

## Risks / Trade-offs

- [Imported content is trusted as system prompt] -> Preview before import, provenance badge, reinforced agent-save warning; documented as consent control only.
- [SSRF via URL or redirects] -> Host allowlist, manual redirect handling re-validating every hop, no custom ports or userinfo in URLs, response size cap and timeout.
- [GitHub unauthenticated rate limit (low per-IP quota)] -> Cache plus stale-while-error, optional token, clear error message.
- [Repo layout differences across sources] -> Entries without a valid `SKILL.md` are skipped; optional per-source `SkillsPath` if needed.
- [Name collisions on import] -> Conflict error with the existing name; user picks another name in the import dialog (the confirm call accepts an optional name override).
- [YAML edge cases in frontmatter] -> Round-trip test cases for colons, quotes, multiline descriptions; reject unparseable frontmatter with a clear error.

## Migration Plan

One EF Core migration: add `skills.SourceUrl`, `skills.IsImported` (default false, so existing rows are unchanged), and the `skill_sources` table with a unique index on `RepoUrl`. Applied automatically at startup. Rollback is reverting the migration; no data is lost for pre-existing skills.

## Open Questions

- ~~Default seeded source versus an empty catalog~~ — **Decided: empty catalog.** Seeding a third-party repository by default would contradict treating imported content as untrusted; admins pick the sources.
