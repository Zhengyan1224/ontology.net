## ADDED Requirements

### Requirement: Rule recommendation endpoint
The system SHALL provide `POST /api/rules/recommend` that accepts an optional natural language hint and returns a list of suggested rules in JSON format.

#### Scenario: Recommend rules without hint
- **WHEN** a POST request is sent to `/api/rules/recommend` with an empty hint
- **THEN** the system SHALL return HTTP 200 with a JSON array of 1-5 suggested rules based on existing entity types and relationships

#### Scenario: Recommend rules with hint
- **WHEN** a POST request is sent to `/api/rules/recommend` with a hint like "payment approvals"
- **THEN** the system SHALL return HTTP 200 with suggested rules relevant to payment approvals

### Requirement: Rule recommendation uses LLM
The system SHALL use the configured LLM service to generate rule suggestions based on the current ontology context (entity types, relationships, existing rules).

#### Scenario: LLM generates suggestions
- **WHEN** the recommendation endpoint is called
- **THEN** the system SHALL invoke the LLM with a prompt containing the ontology context and return the parsed suggestions

### Requirement: Suggested rule format
Each suggested rule SHALL include: `name` (string), `description` (string), `condition` (natural language when-clause), `action` (natural language then-clause), `priority` (integer 1-10), and `explanation` (why this rule is suggested).

#### Scenario: Suggestion structure
- **WHEN** the recommendation endpoint returns results
- **THEN** each suggestion SHALL contain `name`, `description`, `condition`, `action`, `priority`, and `explanation` fields

### Requirement: Review before persist
Recommended rules SHALL NOT be automatically persisted to Neo4j. The system SHALL require an explicit `POST /api/rules` call (existing create endpoint) to save a recommended rule.

#### Scenario: Recommendation does not persist
- **WHEN** a rule recommendation is generated
- **THEN** the suggested rule SHALL NOT appear in the ontology until explicitly created via the rules create endpoint
