## ADDED Requirements

### Requirement: Task-type model routing
The system SHALL route reasoning requests to different LLM models based on task type (`classification`, `reasoning`, `extraction`, `embedding`).

#### Scenario: Classification uses fast model
- **WHEN** `ModelRouter.Resolve("classification", null)` is called
- **THEN** it returns the model ID configured in `ModelRouterConfig.Classification` (default `gpt-4o-mini`)

#### Scenario: Reasoning respects depth
- **WHEN** `ModelRouter.Resolve("reasoning", "deep")` is called
- **THEN** it returns the model ID for `Reasoning.Deep` (default `o1-preview` or configured alternative)

#### Scenario: Unknown task type falls back
- **WHEN** `ModelRouter.Resolve("unknown_task", null)` is called
- **THEN** it returns the `FallbackModel` (default `gpt-4o`)

#### Scenario: Model selection logged to audit
- **WHEN** a reasoning call is made and the model is resolved
- **THEN** the resolved model ID SHALL be recorded in the audit `RawLlmOutput` metadata
