## ADDED Requirements

### Requirement: MCP protocol compliance
The system SHALL expose an MCP (Model Context Protocol) server that AI agents can connect to. The server SHALL support pure Tool mode (no Resources), as required by agent platforms that only support Tool invocation.

#### Scenario: MCP server starts
- **WHEN** the platform starts
- **THEN** an MCP-compatible server endpoint is available for agent connections

### Requirement: ontology.get_entities tool
The MCP Server SHALL expose a `ontology.get_entities` tool that returns a list of entity types, optionally filtered by name or description search.

#### Scenario: Get all entity types
- **WHEN** agent calls ontology.get_entities({})
- **THEN** returns array of { name, description, attribute_count, relationship_count }

#### Scenario: Search entity types
- **WHEN** agent calls ontology.get_entities({ filter: "order" })
- **THEN** returns entity types matching "order" in name or description

### Requirement: ontology.get_entity tool
The MCP Server SHALL expose an `ontology.get_entity` tool that returns detailed information about a single entity type, including its attributes, relationships, and associated rules.

#### Scenario: Get entity details
- **WHEN** agent calls ontology.get_entity({ name: "Order" })
- **THEN** returns full entity type definition with attributes, outgoing/incoming relationships, and linked rules

### Requirement: ontology.get_relationships tool
The MCP Server SHALL expose an `ontology.get_relationships` tool that returns relationship types, optionally filtered.

#### Scenario: Get all relationships
- **WHEN** agent calls ontology.get_relationships({})
- **THEN** returns array of { name, source_entity, target_entity, description }

### Requirement: ontology.get_rules tool
The MCP Server SHALL expose an `ontology.get_rules` tool that returns business rules, optionally filtered by associated entity type.

#### Scenario: Get rules for entity
- **WHEN** agent calls ontology.get_rules({ entity: "Order" })
- **THEN** returns all rules associated with entity type Order

### Requirement: ontology.get_instances tool
The MCP Server SHALL expose an `ontology.get_instances` tool that returns instances of a given entity type, with optional filtering.

#### Scenario: Get instances
- **WHEN** agent calls ontology.get_instances({ type: "Order", filter: { status: "pending" } })
- **THEN** returns matching Order instances with their property values

### Requirement: ontology.get_instance tool
The MCP Server SHALL expose an `ontology.get_instance` tool that returns a single instance by type and ID.

#### Scenario: Get single instance
- **WHEN** agent calls ontology.get_instance({ type: "Order", id: "100" })
- **THEN** returns the full instance data for Order#100

### Requirement: ontology.reason tool
The MCP Server SHALL expose an `ontology.reason` tool that performs LLM-based reasoning with ontology context retrieval, confidence scoring, and structured output.

#### Scenario: Reason via MCP
- **WHEN** agent calls ontology.reason({ question: "Order#100 needs approval?", entity_ids: ["Order/100"] })
- **THEN** returns { conclusion, reasoning_chain, confidence, confidence_level, actions }

### Requirement: ontology.validate tool
The MCP Server SHALL expose an `ontology.validate` tool that checks a proposed decision against defined business rules and reports violations.

#### Scenario: Validate decision
- **WHEN** agent calls ontology.validate({ decision: { action: "cancel_order", entity: "Order/100" } })
- **THEN** returns { is_valid: true/false, violations: [], explanation: "..." }

### Requirement: ontology.explain tool
The MCP Server SHALL expose an `ontology.explain` tool that retrieves the full audit trail for a previous decision by decision_id.

#### Scenario: Explain previous decision
- **WHEN** agent calls ontology.explain({ execution_id: "dec-20260722-001" })
- **THEN** returns complete audit record: question, context_used, input_data, reasoning_chain, confidence, final_decision, timestamp
