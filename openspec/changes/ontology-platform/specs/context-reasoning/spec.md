## ADDED Requirements

### Requirement: Ontology context retrieval pipeline
The system SHALL implement a two-phase retrieval pipeline for ontology context: Phase 1 uses vector search on entity type/relationship/rule descriptions to find entry points, Phase 2 uses graph traversal from entry points to expand related concepts.

#### Scenario: Retrieve context for question
- **WHEN** system receives question "这个订单需要审批吗？"
- **THEN** Phase 1 vector search finds entity type "Order" (score 0.92) and rule "审批规则" (score 0.85); Phase 2 traverses from Order to find relationships (Customer, Approval, Invoice) and associated rules

### Requirement: Vector embedding of ontology elements
Entity type names, descriptions, relationship descriptions, and rule natural language conditions SHALL be embedded and stored as vector properties on their respective Neo4j nodes using Neo4j 5.x native vector index.

#### Scenario: Embed entity type on save
- **WHEN** an entity type is created or its description is modified
- **THEN** the system generates an embedding of the name and description and stores it as a vector property on the Neo4j node

### Requirement: LLM-as-Reasoner
The system SHALL provide a reasoning endpoint that accepts a business question, retrieves ontology context, assembles it into a prompt, and invokes an LLM to produce a structured decision with reasoning chain.

#### Scenario: Reason about a business question
- **WHEN** user asks "订单#100 需要谁审批？" with context including Order entity definition and approval rules
- **THEN** the LLM returns {conclusion: "需要总监审批", reasoning_chain: ["订单金额150000 > 100000，满足规则R-001", "R-001结论：需要总监审批"], confidence: 0.87}

### Requirement: Three-dimensional confidence scoring
Every reasoning result SHALL include three confidence dimensions: reasoning confidence (LLM self-assessment + chain completeness), rule support (proportion of conclusion attributed to active rules), data freshness (time since last data sync for involved entities). An overall confidence SHALL be calculated as the product.

#### Scenario: Compute confidence score
- **WHEN** LLM returns reasoning with 2 rules cited and data synced 5 minutes ago
- **THEN** overall confidence = 0.87 (reasoning) × 1.0 (2/2 rules matched) × 0.95 (fresh data) = 0.83

### Requirement: Confidence threshold enforcement
The system SHALL support configurable confidence thresholds. Results above threshold SHALL be returned normally; results below threshold SHALL include a flag indicating recommended human review.

#### Scenario: Flag low-confidence result
- **WHEN** overall confidence = 0.65 with threshold set to 0.7
- **THEN** response includes confidence_level: "建议人工复核" alongside the conclusion
