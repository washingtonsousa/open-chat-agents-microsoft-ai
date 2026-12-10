# Tasks

## 1. Domain and persistence

- [x] 1.1 Add `SourceUrl` and `IsImported` to `Skill`, create the `SkillSource` entity and `ISkillSourceRepository`, and verify `dotnet build` passes
- [x] 1.2 Add the `IRemoteSkillFetcher` port in Domain (fetch one file, list a source's skills) and verify the solution builds with no new Infrastructure reference in Domain
- [x] 1.3 Configure `skills` columns and the `skill_sources` table (unique `RepoUrl`) in `AppDbContext`, implement `SkillSourceRepository`, generate the migration, and verify `dotnet ef migrations has-pending-model-changes` reports none
- [x] 1.4 Add the optional GitHub token and cache TTL settings to `AppOptions`, document them in README config table, and verify the app starts with and without them

## 2. SKILL.md format and export (skill-export)

- [x] 2.1 Implement `SkillMarkdown.Parse/Serialize` in Application and verify with a throwaway test or console check that names, descriptions with colons/quotes/newlines, and missing-frontmatter errors behave per the spec
- [x] 2.2 Add `SkillService.ExportAsync` and `GET /skills/{id}/download` returning an attachment `SKILL.md`, and verify with an authenticated `curl` (200, headers, body) plus 404 and 401 cases
- [x] 2.3 Add a download action on the skills page using authenticated fetch plus blob URL, and verify in the browser that the file downloads with the expected content
- [x] 2.4 Verify the round trip: export a skill, feed the file to the preview endpoint once it exists (revisit after 3.3), and confirm identical name, description, and content

## 3. Import by URL (skill-import)

- [x] 3.1 Implement the GitHub fetcher in Infrastructure: host allowlist, blob-to-raw normalization, manual redirect handling re-checking every hop, size cap, timeout; verify with `curl` against the preview endpoint using a disallowed host, a redirecting URL, and an oversized file
- [x] 3.2 Add `SkillService.PreviewImportAsync` and `ImportAsync` (re-fetch on confirm, optional name override, conflict on duplicate name, records `SourceUrl` and `IsImported`) and verify preview persists nothing and confirm creates exactly one skill
- [x] 3.3 Expose `POST /skills/import/preview` and `POST /skills/import`, include bundled-files notice in the preview, and verify both with a real public `SKILL.md` URL and the error scenarios in the spec
- [x] 3.4 Add `is_imported` and `source_url` to skill DTOs and frontend types, and verify `npm run build` passes
- [x] 3.5 Build the import dialog (URL input, preview, name override on conflict, confirm) and verify in the browser an end-to-end import from a public URL
- [x] 3.6 Show the imported badge and source URL in the skills list/detail and skill multi-select, and verify locally created skills show no badge

## 4. Import risk warning (skill-import)

- [x] 4.1 Expose enough agent data (skill `is_imported`, MCP server kind and built-in key) for `AgentForm` to evaluate the risky combination, and verify `AgentResponse` carries it
- [x] 4.2 Add the reinforced confirmation on agent save for imported skill plus filesystem or external MCP, and verify the three spec scenarios manually (filesystem, external MCP, no risky combination)

## 5. Catalog (skill-catalog)

- [x] 5.1 Implement source listing in the GitHub fetcher (contents API, skip entries without a valid `SKILL.md`), with `IMemoryCache` TTL plus stale copy and optional token; verify cache hit, stale-on-rate-limit, and error-without-cache behaviors
- [x] 5.2 Add `SkillSourceService` and admin-only CRUD on `/skill-sources` (host allowlist and duplicate checks), and verify non-admin gets forbidden and a non-GitHub URL gets a validation error
- [x] 5.3 Add `GET /skill-sources/{id}/skills` for any authenticated user and verify it lists a real public repository's skills
- [x] 5.4 Build the catalog browse screen (source selector, list, preview, import through the existing dialog flow) and the admin source management UI, add navigation entries, and verify end to end in the browser
- [x] 5.5 Decide the default catalog state (seeded public source or empty) per the design open question, implement it, and verify a fresh database behaves as decided

## 6. Documentation and integration checks

- [x] 6.1 Update `spec.md` and `CLAUDE.md` with the new endpoints, entities, fetcher port, allowlist, and security notes, and verify the documented migration and config names match the code
- [x] 6.2 Run the full stack with Docker Compose and verify export, import by URL, catalog browse and import, and the agent-save warning together in one session
