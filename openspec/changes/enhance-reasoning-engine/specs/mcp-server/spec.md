## MODIFIED Requirements

### Requirement: ontology.reason tool (extended)
The MCP Server's `ontology.reason` tool SHALL accept optional parameters `depth`, `live_queries`, `template_name`, and `cache_bypass` alongside the existing `question` and `entity_ids`.

#### Scenario: Reason with depth
- **WHEN** agent calls ontology.reason({ question: "...", depth: "deep" })
- **THEN** the tool returns a DecisionResult produced by the `deep` reasoning depth profile

#### Scenario: Reason with live queries
- **WHEN** agent calls ontology.reason({ question: "...", live_queries: [{ datasource_id, query_name }] })
- **THEN** the tool returns a DecisionResult that includes live query data in its context

#### Scenario: Reason with cache bypass
- **WHEN** agent calls ontology.reason({ question: "...", cache_bypass: true })
- **THEN** the tool bypasses the semantic cache and always calls the LLM

#### Scenario: Backward compatible
- **WHEN** agent calls ontology.reason({ question: "..." }) without new parameters
- **THEN** the behavior is identical to the previous version (standard depth, no live queries, default template, cache enabled)
