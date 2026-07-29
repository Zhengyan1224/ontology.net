## ADDED Requirements

### Requirement: Export entity types
The system SHALL provide `GET /api/export/entity-types` that returns all entity types as a JSON array.

#### Scenario: Export entity types succeeds
- **WHEN** a GET request is sent to `/api/export/entity-types`
- **THEN** the system SHALL return HTTP 200 with a JSON array of all entity types

### Requirement: Export entities
The system SHALL provide `GET /api/export/entities` that returns all entity instances as a JSON array.

#### Scenario: Export entities succeeds
- **WHEN** a GET request is sent to `/api/export/entities`
- **THEN** the system SHALL return HTTP 200 with a JSON array of all entity instances

### Requirement: Export relationships
The system SHALL provide `GET /api/export/relationships` that returns all relationships as a JSON array.

#### Scenario: Export relationships succeeds
- **WHEN** a GET request is sent to `/api/export/relationships`
- **THEN** the system SHALL return HTTP 200 with a JSON array of all relationships

### Requirement: Export rules
The system SHALL provide `GET /api/export/rules` that returns all rules as a JSON array.

#### Scenario: Export rules succeeds
- **WHEN** a GET request is sent to `/api/export/rules`
- **THEN** the system SHALL return HTTP 200 with a JSON array of all rules

### Requirement: Import entity types
The system SHALL provide `POST /api/import/entity-types` that accepts a JSON array of entity types and creates them in Neo4j.

#### Scenario: Import entity types succeeds
- **WHEN** a POST request is sent to `/api/import/entity-types` with a valid JSON array
- **THEN** the system SHALL return HTTP 201 with a summary of created records

#### Scenario: Import duplicate entity types
- **WHEN** a POST request is sent to `/api/import/entity-types` with entity types that already exist
- **THEN** the system SHALL skip duplicates and return HTTP 200 with a summary including `skipped` count

### Requirement: Import entities
The system SHALL provide `POST /api/import/entities` that accepts a JSON array of entity instances and creates them in Neo4j.

#### Scenario: Import entities succeeds
- **WHEN** a POST request is sent to `/api/import/entities` with a valid JSON array
- **THEN** the system SHALL return HTTP 201 with a summary of created records

### Requirement: Import relationships
The system SHALL provide `POST /api/import/relationships` that accepts a JSON array of relationships and creates them in Neo4j.

#### Scenario: Import relationships succeeds
- **WHEN** a POST request is sent to `/api/import/relationships` with a valid JSON array
- **THEN** the system SHALL return HTTP 201 with a summary of created records

### Requirement: Import rules
The system SHALL provide `POST /api/import/rules` that accepts a JSON array of rules and creates them in Neo4j.

#### Scenario: Import rules succeeds
- **WHEN** a POST request is sent to `/api/import/rules` with a valid JSON array
- **THEN** the system SHALL return HTTP 201 with a summary of created records
