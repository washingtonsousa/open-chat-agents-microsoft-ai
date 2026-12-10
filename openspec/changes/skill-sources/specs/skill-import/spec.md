# Spec Delta

## Purpose

Lets users bring a public `SKILL.md` from GitHub into the platform safely, with a preview before persisting, recorded provenance, and warnings about the risk of third-party instructions.

## ADDED Requirements

### Requirement: Preview an import by URL
The system SHALL fetch a `SKILL.md` from a GitHub URL supplied by an authenticated user and return its parsed name, description, content, and source URL without persisting anything.

#### Scenario: Blob URL preview
- **WHEN** a user submits a `github.com` blob URL pointing to a valid `SKILL.md`
- **THEN** the system returns the parsed name, description, content, and the resolved raw source URL, and no skill is created

#### Scenario: Raw URL preview
- **WHEN** a user submits a `raw.githubusercontent.com` URL pointing to a valid `SKILL.md`
- **THEN** the system returns the parsed preview

#### Scenario: Missing or invalid frontmatter
- **WHEN** the fetched file lacks a frontmatter `name` or is not valid markdown text
- **THEN** the system rejects the preview with a validation error describing what is missing

### Requirement: Restrict outbound fetching
The system SHALL fetch remote skill content only from an allowlist of hosts (`github.com` and `raw.githubusercontent.com`) and SHALL NOT follow redirects to any other host.

#### Scenario: Disallowed host
- **WHEN** a user submits a URL whose host is not on the allowlist
- **THEN** the system refuses the request without making any outbound call

#### Scenario: Redirect off the allowlist
- **WHEN** an allowed URL redirects to a host outside the allowlist
- **THEN** the system aborts the fetch and returns an error

#### Scenario: Oversized content
- **WHEN** the remote file exceeds the maximum accepted size
- **THEN** the system aborts the fetch and returns a validation error

### Requirement: Confirm the import
The system SHALL create a skill only after the user explicitly confirms a previewed import, recording the source URL and marking the skill as imported.

#### Scenario: Confirmed import
- **WHEN** a user confirms a previewed import
- **THEN** a skill is created with the previewed name, description, and content, owned by that user, with its source URL stored and the imported flag set

#### Scenario: Name already exists
- **WHEN** a user confirms an import whose name matches an existing skill
- **THEN** the system rejects it with a conflict error and does not overwrite the existing skill, so the user can choose a different name

### Requirement: Show provenance
The system SHALL display, wherever a skill is shown to users, an "imported" badge and its source URL for imported skills.

#### Scenario: Imported skill in the skills list
- **WHEN** a user views an imported skill
- **THEN** the interface shows the imported badge and the source URL

#### Scenario: Locally created skill
- **WHEN** a user views a skill created in the editor or by chat
- **THEN** no imported badge is shown

### Requirement: Warn when attaching imported skills to powerful agents
The system SHALL show a reinforced confirmation before saving an agent that combines an imported skill with the filesystem built-in tool or any external MCP server.

#### Scenario: Imported skill with filesystem tool
- **WHEN** a user saves an agent that has an imported skill and the filesystem built-in tool
- **THEN** the interface requires an explicit confirmation that names the imported skill and the risk before saving

#### Scenario: Imported skill with external MCP server
- **WHEN** a user saves an agent that has an imported skill and at least one external MCP server
- **THEN** the interface requires the same explicit confirmation

#### Scenario: No risky combination
- **WHEN** a user saves an agent with an imported skill but only the datetime or skill-creator built-in tools
- **THEN** no extra confirmation is required

### Requirement: Bundled files are not imported
The system SHALL import only the `SKILL.md` text and SHALL tell the user that bundled scripts or assets are not supported.

#### Scenario: Skill folder with extra files
- **WHEN** the previewed skill's source folder contains files other than `SKILL.md`
- **THEN** the preview notes that those files will not be imported
