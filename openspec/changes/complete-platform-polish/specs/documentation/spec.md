## ADDED Requirements

### Requirement: API reference documentation
The system SHALL ship with Markdown API reference docs covering all public endpoints.

#### Scenario: All endpoints documented
- **WHEN** a developer opens `docs/api/README.md`
- **THEN** they SHALL find a table of contents linking to documentation for each API group: Ontology, Reasoning, Datasources, Callbacks, MCP, System

#### Scenario: Individual endpoint doc
- **WHEN** a developer opens any endpoint doc (e.g., `docs/api/reason.md`)
- **THEN** the doc SHALL include: HTTP method, path, request body schema (with example), response schema (with example), possible error codes

### Requirement: Architecture overview
The system SHALL include an architecture document explaining the platform's design.

#### Scenario: Architecture doc exists
- **WHEN** a developer opens `docs/architecture.md`
- **THEN** they SHALL find a high-level description of the system: components (API, MCP, scanners, Neo4j, LLM), data flow for a reasoning request, and key design decisions

### Requirement: Deployment guide
The system SHALL include a deployment guide for production use.

#### Scenario: Deployment guide exists
- **WHEN** a developer opens `docs/deployment.md`
- **THEN** they SHALL find: prerequisites, configuration via environment variables, Docker Compose setup, Neo4j setup instructions, and health check information

### Requirement: Runbook
The system SHALL include an operations runbook.

#### Scenario: Runbook exists
- **WHEN** a developer opens `docs/runbook.md`
- **THEN** they SHALL find: startup procedure, common troubleshooting steps, log locations, and how to restart services
