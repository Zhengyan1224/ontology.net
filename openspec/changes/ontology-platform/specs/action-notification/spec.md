## ADDED Requirements

### Requirement: Standardized decision output format
The `ontology.reason` endpoint SHALL output decisions in a standardized format: decision_id, conclusion, reasoning_path, confidence, and an actions array (each with action name, params, target_entity_id).

#### Scenario: Receive structured decision
- **WHEN** ontology.reason processes a question about Order#100
- **THEN** output includes { decision_id: "dec-...", conclusion: "需要取消订单#100", actions: [{ action: "cancel_order", params: { reason: "逾期30天" }, target_entity: "Order/100" }], confidence: 0.83 }

### Requirement: HTTP callback dispatch
The system SHALL POST decision results (including actions) to pre-registered business system callback URLs. Callback configuration SHALL be settable per-business-system or globally.

#### Scenario: Dispatch decision via callback
- **WHEN** a decision is produced with actions to execute
- **THEN** the system POSTs the decision JSON to the configured callback URL with Content-Type: application/json

### Requirement: Callback retry with idempotency
If the callback HTTP request fails (timeout, non-2xx response), the system SHALL retry up to 3 times with exponential backoff. Each callback SHALL include an idempotency key (decision_id) to allow business systems to deduplicate.

#### Scenario: Retry failed callback
- **WHEN** first callback attempt returns 503
- **THEN** the system waits ~2 seconds, retries; if fails again, waits ~4 seconds, retries; final attempt after ~8 seconds

### Requirement: Feedback endpoint
The system SHALL expose an `ontology.feedback` endpoint for business systems to report execution results back. The endpoint SHALL accept execution_id, status (success/failure), and optional result data.

#### Scenario: Receive execution feedback
- **WHEN** business system calls ontology.feedback({ execution_id: "exec-001", status: "success", result: { cancelled_at: "2026-07-22T15:00:00" } })
- **THEN** the system updates the corresponding decision audit log and optionally updates ontology instances

### Requirement: Action registration
Business actions SHALL be registered in the ontology model as Action nodes in Neo4j. Each action SHALL define name, description, input parameters (name, type, required flag), and notification configuration.

#### Scenario: Register a new action
- **WHEN** user registers action "cancel_order" with params { order_id: string, required: true } and { reason: string, required: false }
- **THEN** the system creates an Action node in Neo4j with the defined metadata
