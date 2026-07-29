## ADDED Requirements

### Requirement: ontology.version_diff tool
The MCP Server SHALL expose a read-only `ontology.version_diff` tool that computes and returns the delta between two version snapshots identified by their `version_tag`.

#### Scenario: Diff between two consecutive snapshots
- **WHEN** agent calls ontology.version_diff({ from: "v1.0", to: "v1.1" })
- **THEN** returns { from, to, summary: { added: N, modified: M, deprecated: K }, changes: [ { kind: "ADD" | "MODIFY" | "DEPRECATE", object_type, object_name, from_state?, to_state? } ] }

#### Scenario: Diff returns empty when tags are identical
- **WHEN** agent calls ontology.version_diff({ from: "v1.0", to: "v1.0" })
- **THEN** returns { from, to, summary: { added: 0, modified: 0, deprecated: 0 }, changes: [] } with HTTP 200

#### Scenario: Unknown version tag
- **WHEN** agent calls ontology.version_diff({ from: "v1.0", to: "nonexistent" })
- **THEN** returns an error with code "NOT_FOUND" and a message naming the unresolved tag

### Requirement: Deterministic ordering of change records
The `ontology.version_diff` tool SHALL return change records in a deterministic order: by `object_type` (entity, relationship, attribute, rule), then by `object_name`, then by `kind` (ADD, MODIFY, DEPRECATE).

#### Scenario: Stable ordering across calls
- **WHEN** agent calls ontology.version_diff with the same arguments twice
- **THEN** both responses contain identical ordering of change records

### Requirement: Diff is computed on demand
The `ontology.version_diff` tool SHALL compute the diff on demand at invocation time by deserializing both snapshots and SHALL NOT require pre-stored diff records.

#### Scenario: Two calls compute identical content
- **WHEN** agent calls the tool with the same argument pair twice
- **THEN** both responses contain identical content (modulo timestamps in response envelope)
