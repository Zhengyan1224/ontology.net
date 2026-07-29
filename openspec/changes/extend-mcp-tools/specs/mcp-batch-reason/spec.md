## ADDED Requirements

### Requirement: ontology.batch_reason tool
The MCP Server SHALL expose an `ontology.batch_reason` tool that accepts an array of independent reasoning requests and returns a `DecisionResult` per item plus a unified confidence rollup.

#### Scenario: Batch of three questions
- **WHEN** agent calls ontology.batch_reason({ questions: [ { question, entity_ids? }, ... ] }) with three entries
- **THEN** returns { results: [ { ...DecisionResult } ], rollup: { worst_confidence, average_confidence, worst_dimension, count } }

#### Scenario: Single-item batch
- **WHEN** agent calls ontology.batch_reason with one entry
- **THEN** returns results array of length 1 and a rollup where count = 1

#### Scenario: Empty batch is rejected
- **WHEN** agent calls ontology.batch_reason({ questions: [] })
- **THEN** returns an error with code "INVALID_ARGUMENT"

### Requirement: Bounded concurrency
The `ontology.batch_reason` tool SHALL execute individual reasoning requests with bounded parallelism governed by `McpEvents.MaxBatchConcurrency` (default 5).

#### Scenario: High batch size is throttled, not rejected
- **WHEN** agent calls ontology.batch_reason with 15 questions and MaxBatchConcurrency = 5
- **THEN** the tool returns 15 results; up to 5 are processed in parallel at any instant

#### Scenario: Per-item timeout surfaces as inline error
- **WHEN** an individual reasoning request exceeds `McpEvents.BatchTimeoutSeconds`
- **THEN** the corresponding entry in results has `error: { code: "TIMEOUT", message }` and rollup.count excludes it from average confidence

### Requirement: Partial-failure semantics
The `ontology.batch_reason` tool SHALL report failures inline per item and SHALL always return HTTP 200 at the MCP tool layer when at least one item is processable.

#### Scenario: Mixed success and failure
- **WHEN** agent calls ontology.batch_reason with [q1, q2] where q1 succeeds and q2 fails
- **THEN** results array contains two entries: q1 with a full DecisionResult, q2 with an `error` field; rollup reflects only the successful entry
