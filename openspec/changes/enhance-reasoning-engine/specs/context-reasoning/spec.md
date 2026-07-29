## MODIFIED Requirements

### Requirement: Context assembly
The system SHALL retrieve ontology context relevant to the user's question, SHALL resolve to a configured prompt template (not hardcoded), SHALL support optional live query injection, and SHALL respect the requested reasoning depth.

#### Scenario: Retrieve context at specified depth
- **WHEN** `depth: "fast"` is used
- **THEN** context retrieval returns up to 5 entity types and no graph expansion
- **WHEN** `depth: "deep"` is used
- **THEN** context retrieval returns up to 50+ entity types with full graph traversal

#### Scenario: Prompt resolved from template
- **WHEN** a reasoning call is made with `template_name: "reasoning"`
- **THEN** the system prompt is loaded from `prompts/reasoning.v<N>.json` instead of the hardcoded string
- **WHEN** no template name is specified
- **THEN** the default template (`reasoning` latest version) is used

#### Scenario: Live query results in context
- **WHEN** live queries are specified
- **THEN** their results are formatted as additional context sections under "=== Live Query Results ==="

### Requirement: LLM reasoning invocation
The system SHALL invoke the LLM with the assembled prompt, routed through the model router, optionally checked against the semantic cache, and supporting streaming output.

#### Scenario: Cache checked before LLM call
- **WHEN** `cache_bypass` is not set
- **THEN** `SemanticCacheService.TryGet` is checked before any LLM call
- **WHEN** a cache hit occurs
- **THEN** the cached `DecisionResult` is returned immediately without LLM invocation

#### Scenario: Streaming path available
- **WHEN** the caller uses the SSE streaming endpoint
- **THEN** the LLM result is streamed token-by-token via `ChatStreamingAsync` instead of a single `ChatAsync` call
