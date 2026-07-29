## ADDED Requirements

### Requirement: ontology.search tool
The MCP Server SHALL expose a read-only `ontology.search` tool that performs natural-language semantic search over entity types and relationships, returning ranked results drawn from the existing vector index and graph traversal pipeline.

#### Scenario: Search with a natural language query
- **WHEN** agent calls ontology.search({ query: "how is an order approved" })
- **THEN** returns an array of ranked results, each with { kind: "entity" | "relationship", name, description, score, matched_terms }; results are ordered by descending score

#### Scenario: Search with result limit
- **WHEN** agent calls ontology.search({ query: "approval", limit: 5 })
- **THEN** returns at most 5 results

#### Scenario: Empty query is rejected
- **WHEN** agent calls ontology.search({ query: "" })
- **THEN** returns an error with code "INVALID_ARGUMENT" and a message indicating the query must be non-empty

#### Scenario: No matches
- **WHEN** agent calls ontology.search({ query: "nonexistent_concept_xyz" })
- **THEN** returns an empty results array with HTTP 200 status

### Requirement: Reuse of context retrieval pipeline
The `ontology.search` tool SHALL reuse `ContextRetrievalService` for vector search and graph expansion, and SHALL NOT issue raw Cypher or embedding API calls directly.

#### Scenario: Reuse is observable in errors
- **WHEN** ContextRetrievalService raises an exception because the vector index is unavailable
- **THEN** the tool surfaces a structured error with code "INTERNAL" and a message naming ContextRetrievalService as the source
