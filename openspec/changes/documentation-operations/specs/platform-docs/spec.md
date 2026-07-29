## ADDED Requirements

### Requirement: README documentation
The `README.md` SHALL contain: architecture overview, quick-start guide, configuration reference, REST API table, MCP tools table, Docker deployment instructions, and upgrade guide.

#### Scenario: Architecture diagram in README
- **WHEN** a developer reads the README
- **THEN** they see an ASCII or Mermaid architecture diagram showing the platform components and data flow

#### Scenario: Configuration reference
- **WHEN** a developer reads the Configuration Reference section
- **THEN** every `appsettings.json` section is documented with key, type, default, and description

#### Scenario: REST API table
- **WHEN** a developer reads the API Reference section
- **THEN** they see a table of all REST endpoints with method, path, description, and example

#### Scenario: MCP tools table
- **WHEN** a developer reads the MCP Reference section
- **THEN** they see a table of all MCP tools with name, title, readonly flag, parameters, and description

### Requirement: Upgrade guide
The README SHALL include a section on upgrading between platform versions (database migrations, config changes, breaking changes).

#### Scenario: Upgrading from v1.0 to v1.1
- **WHEN** an operator reads the upgrade guide
- **THEN** they see specific steps: Neo4j compatibility check, config diff, new required fields, and rollback instructions
