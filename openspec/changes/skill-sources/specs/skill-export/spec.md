# Spec Delta

## Purpose

Lets users take a skill out of the platform as a portable `SKILL.md` file, and defines the `SKILL.md` format that import capabilities also rely on.

## ADDED Requirements

### Requirement: Download a skill as SKILL.md
The system SHALL let any authenticated user download any existing skill as a `SKILL.md` file.

#### Scenario: Successful download
- **WHEN** an authenticated user requests the download of an existing skill
- **THEN** the system returns a file named `SKILL.md` as an attachment with a markdown content type

#### Scenario: Skill does not exist
- **WHEN** an authenticated user requests the download of a skill id that does not exist
- **THEN** the system responds with a not-found error

#### Scenario: Unauthenticated request
- **WHEN** a request without a valid token asks for a skill download
- **THEN** the system rejects it as unauthorized

### Requirement: SKILL.md file shape
The exported file SHALL start with a YAML frontmatter block holding the skill `name` and `description`, followed by the skill content as the markdown body.

#### Scenario: Frontmatter and body
- **WHEN** a skill named "code-review" with a description and markdown content is exported
- **THEN** the file begins with a `---` delimited frontmatter containing `name: code-review` and the description, and the body after it equals the skill content

#### Scenario: Special characters in description
- **WHEN** a skill description contains colons, quotes, or newlines
- **THEN** the exported frontmatter remains valid YAML and parses back to the same description

### Requirement: Export and import round trip
A file exported by the system SHALL be accepted by the import preview and yield the same name, description, and content.

#### Scenario: Round trip
- **WHEN** an exported `SKILL.md` is parsed by the import preview
- **THEN** the previewed name, description, and content equal those of the original skill
