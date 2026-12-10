# Spec Delta

## Purpose

Lets admins register GitHub repositories as skill sources and lets users browse, preview, and import the skills they offer without hunting for URLs.

## ADDED Requirements

### Requirement: Manage skill sources
The system SHALL let admins create, list, and delete skill sources, each identified by a GitHub repository URL; non-admin users SHALL NOT be able to change them.

#### Scenario: Admin adds a source
- **WHEN** an admin submits a valid GitHub repository URL
- **THEN** the system stores the source and returns it in the sources list

#### Scenario: Non-admin attempts to add a source
- **WHEN** a non-admin user tries to create or delete a source
- **THEN** the system rejects the request as forbidden

#### Scenario: Non-GitHub URL
- **WHEN** an admin submits a URL whose host is not on the allowlist
- **THEN** the system rejects it with a validation error

#### Scenario: Duplicate source
- **WHEN** an admin adds a repository URL that is already registered
- **THEN** the system rejects it with a conflict error

### Requirement: Browse a source
The system SHALL let any authenticated user list the skills available in a registered source, each with name and description.

#### Scenario: Listing skills
- **WHEN** a user opens a source
- **THEN** the system lists each skill found in the source with its name and description

#### Scenario: Entry without a valid SKILL.md
- **WHEN** a folder in the source has no parseable `SKILL.md`
- **THEN** it is omitted from the list and does not fail the whole listing

#### Scenario: Source unreachable
- **WHEN** the source cannot be fetched and no cached listing exists
- **THEN** the system returns an error that identifies the source as unavailable

### Requirement: Import from a source
The system SHALL let a user preview and import a skill from a source through the same preview, confirmation, provenance, and collision rules as import by URL.

#### Scenario: Import from catalog
- **WHEN** a user selects a skill in a source and confirms the preview
- **THEN** the skill is created as imported, with the source URL recorded

### Requirement: Cache listings and respect rate limits
The system SHALL cache source listings for a bounded time, SHALL use a configured GitHub token when one is present, and SHALL serve stale cached data with a notice when GitHub rate-limits requests.

#### Scenario: Repeated browse within the cache window
- **WHEN** a user browses a source again within the cache window
- **THEN** the system serves the cached listing without calling GitHub

#### Scenario: Rate limited with cache available
- **WHEN** GitHub responds with a rate-limit error and a cached listing exists
- **THEN** the system returns the cached listing and indicates it may be outdated

#### Scenario: Rate limited without cache
- **WHEN** GitHub responds with a rate-limit error and no cached listing exists
- **THEN** the system returns an error stating the rate limit and suggests configuring a token
