## ADDED Requirements

### Requirement: ontology.trace tool
The MCP Server SHALL expose a read-only `ontology.trace` tool that reconstructs the causal chain for a past decision identified by `execution_id`, returning ordered `TraceStep` records.

#### Scenario: Trace for a known decision
- **WHEN** agent calls ontology.trace({ execution_id: "dec-20260722-001" })
- **THEN** returns { execution_id, steps: [ { step_index, kind, description, evidence_refs[] } ], source: "audit+reasoning" } where kind is one of `retrieval`, `inference`, `rule_application`, `callback`

#### Scenario: Trace for an unknown execution_id
- **WHEN** agent calls ontology.trace({ execution_id: "nonexistent" })
- **THEN** returns an error with code "NOT_FOUND"

### Requirement: Trace derivation sources
The `ontology.trace` tool SHALL assemble the causal chain from `AuditService` records (InputData, RawLlmOutput, validated_rules metadata) and SHALL NOT require a separate persistent trace store.

#### Scenario: Missing reasoning_chain is graceful
- **WHEN** an audit record lacks the `reasoning_chain` field (e.g., legacy record)
- **THEN** the tool returns a single TraceStep with kind "inference" and a description noting that detailed chain was unavailable

### Requirement: Evidence references are resolvable
Each `evidence_refs` entry returned by the tool SHALL contain a `kind` (`entity`, `relationship`, `rule`, `instance`, `audit_record`) and an `id` that resolves through an existing ontology.* or /api/* read endpoint.

#### Scenario: Rule evidence resolves via existing endpoint
- **WHEN** a TraceStep's evidence_refs includes { kind: "rule", id: "rule-42" }
- **THEN** the rule can be retrieved either through ontology.get_rules({ entity }) (if associated) or via the existing REST endpoint `GET /api/rules/rule-42`

### Requirement: Trace is read-only and read-only at the audit layer
The `ontology.trace` tool SHALL NOT modify audit records or write new audit entries.

#### Scenario: Calling trace produces no new audit entries
- **WHEN** an agent calls ontology.trace for execution_id X
- **THEN** no new audit JSONL line is appended as a result of the call
