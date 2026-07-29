## ADDED Requirements

### Requirement: Reasoning depth profiles
The reasoning endpoint SHALL accept an optional `depth` parameter with values `fast`, `standard` (default), or `deep`.

#### Scenario: Fast depth returns abbreviated reasoning
- **WHEN** `depth: "fast"` is specified
- **THEN** context retrieval is limited to 5 entity types, the prompt template uses the `fast` variant, and `ModelRouter` resolves to the `classification` model

#### Scenario: Standard depth is default
- **WHEN** no `depth` is specified
- **THEN** the behavior is identical to the current default (up to 20 entities, full context, `reasoning/standard` model)

#### Scenario: Deep depth performs full analysis
- **WHEN** `depth: "deep"` is specified
- **THEN** context retrieval expands to 50+ entities with graph traversal, the prompt includes step-by-step chain-of-thought instructions, live queries are automatically suggested, and `ModelRouter` resolves to `reasoning/deep` model

#### Scenario: Invalid depth value rejected
- **WHEN** `depth: "extreme"` is specified
- **THEN** the endpoint returns HTTP 400 with code `INVALID_ARGUMENT` listing valid values

### Requirement: Depth profile configuration
Depth profiles SHALL be configurable in `appsettings.json` under `ReasoningDepthConfig`.

#### Scenario: Override default depth values
- **WHEN** `ReasoningDepthConfig.Fast.MaxEntities` is set to 10
- **THEN** the `fast` depth retrieves up to 10 entity types instead of the default 5

### Requirement: Depth affects confidence scoring
The data freshness confidence dimension SHALL be adjusted by depth: `fast` = 0.8, `standard` = 1.0, `deep` = 1.0 (deeper profiles demand fresher data implicitly).

#### Scenario: Fast depth discounts freshness
- **WHEN** `depth: "fast"` is used
- **THEN** the `DataFreshness` confidence component is capped at 0.8 regardless of actual data age
