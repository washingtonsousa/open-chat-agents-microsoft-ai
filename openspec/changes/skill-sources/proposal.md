# Proposal

## Why

Skills can only be created by hand in the markdown editor or through the `skill-creator` chat tool, and they cannot leave the platform. Public skills written in the `SKILL.md` format already exist in GitHub repositories, and users want to reuse them (and share their own) without copy-pasting. Importing third-party markdown into an agent's system prompt is a prompt-injection vector (agents can have filesystem write and authenticated MCP servers), so the import path has to carry provenance and warnings from day one.

## What Changes

- **Export (A)**: any authenticated user can download any skill as a `SKILL.md` file (YAML frontmatter with `name` and `description`, markdown body = skill content).
- **Import by URL (B)**: a user pastes a GitHub URL (blob or raw) to a `SKILL.md`; the server fetches it behind a host allowlist, returns a preview without persisting, and the user confirms to create the skill. Imported skills record their `SourceUrl` and are flagged as imported.
- **Catalog (C)**: an admin registers skill sources (GitHub repositories); any user can browse a source's skills, preview one, and import it through the same flow as B. Listing is cached server-side and supports an optional GitHub token to avoid the unauthenticated rate limit.
- **Import warnings**: the UI shows an "imported" badge with the source URL on skills; attaching an imported skill to an agent that has the filesystem built-in tool or any external MCP server shows a reinforced confirmation warning.
- Skills that ship scripts or assets in the source folder are imported as `SKILL.md` text only, with an explicit notice that bundled files are not supported.
- Name collisions on import are surfaced to the user (the skill `Name` is unique) instead of silently overwriting.

## Capabilities

### New Capabilities
- `skill-export`: downloading a skill as a standards-shaped `SKILL.md` file, including the shared `SKILL.md` parse/serialize contract.
- `skill-import`: previewing and importing a skill from a public GitHub URL, with SSRF-safe fetching, provenance recording, collision handling, and import-risk warnings.
- `skill-catalog`: admin-managed skill sources (GitHub repositories) and browsing/previewing/importing their skills, including caching and rate-limit behavior.

### Modified Capabilities
<!-- None: openspec/specs/ is empty; existing skill behavior is not yet captured as a spec. -->

## Impact

- **Domain**: `Skill` gains `SourceUrl` (nullable) and an imported flag; new `SkillSource` entity (repo URL, optional path, created by); new port for fetching remote skill content.
- **Application**: `SkillService` gains export/import-preview/import; new `SkillSourceService`; a `SKILL.md` parser/serializer shared by all three capabilities.
- **Infrastructure**: GitHub-backed fetcher with host allowlist, response caching, optional token via `AppOptions`; `SkillSourceRepository`; new EF Core migration.
- **Api**: `GET /skills/{id}/download`, `POST /skills/import/preview`, `POST /skills/import`, admin CRUD on `/skill-sources`, `GET /skill-sources/{id}/skills`.
- **Frontend**: download action on skills, import dialog with preview, imported badge, catalog browse screen, admin source management, reinforced warning when attaching imported skills in `AgentForm`.
- **Security**: new outbound HTTP surface (allowlisted); third-party content enters system prompts.
- **Out of scope**: executing bundled scripts, a proprietary registry, updating/re-syncing an imported skill from its source, the `/` invocation palette (separate change).
