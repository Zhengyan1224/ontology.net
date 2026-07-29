## ADDED Requirements

### Requirement: Admin dashboard
The system SHALL serve a single-page admin dashboard at the application root URL (`/`).

#### Scenario: Dashboard loads
- **WHEN** user navigates to `/`
- **THEN** the server returns `index.html` with linked CSS and JS assets

#### Scenario: Dashboard shows platform status
- **WHEN** the dashboard page loads
- **THEN** it SHALL fetch `/api/health` and display overall status (healthy/degraded/unhealthy)

### Requirement: Ontology entity browser
The frontend SHALL provide a page to browse, search, and view ontology entity types.

#### Scenario: List entity types
- **WHEN** user navigates to the Entities page
- **THEN** the frontend SHALL call the MCP tool or REST API and display entity types in a table (name, description, attribute count)

#### Scenario: View entity detail
- **WHEN** user clicks an entity type
- **THEN** the frontend SHALL display its full details: attributes, relationships, and associated rules

### Requirement: Reasoning console
The frontend SHALL provide a console for submitting reasoning questions and viewing results.

#### Scenario: Submit question and see result
- **WHEN** user types a question and clicks "Reason"
- **THEN** the frontend SHALL POST to `/api/reason` and display the conclusion, reasoning chain, confidence, and actions

#### Scenario: Stream reasoning
- **WHEN** user toggles "Stream" mode and submits a question
- **THEN** the frontend SHALL connect to `GET /api/reason/stream?question=...` and display tokens as they arrive

### Requirement: Datasource manager
The frontend SHALL provide a page to view and manage datasource connections.

#### Scenario: List datasources
- **WHEN** user navigates to the Datasources page
- **THEN** the frontend SHALL display registered datasources with provider, name, scan status

#### Scenario: Add datasource
- **WHEN** user fills in the datasource form (name, provider, connection string) and submits
- **THEN** the frontend SHALL POST to `/api/datasources` and display the newly created datasource

#### Scenario: Trigger scan
- **WHEN** user clicks "Scan" on a datasource
- **THEN** the frontend SHALL POST to `/api/datasources/{id}/scan` and display scan results (tables, views, entities, relationships)

### Requirement: MCP playground
The frontend SHALL provide a tool testing page for MCP tools.

#### Scenario: Execute MCP tool
- **WHEN** user selects a tool, fills in parameters, and clicks "Execute"
- **THEN** the frontend SHALL connect to MCP SSE endpoint, send the tool call, and display the result

### Requirement: Visualization
The frontend SHALL render a basic graph visualization of the ontology (entities as nodes, relationships as edges).

#### Scenario: Graph loads
- **WHEN** user navigates to the Graph page
- **THEN** the frontend SHALL fetch entities and relationships and render them as an interactive graph (using a canvas or SVG-based approach)
