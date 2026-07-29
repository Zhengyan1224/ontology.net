## ADDED Requirements

### Requirement: Three-mode rule editor
The system SHALL provide three editing modes for business rules: Mode 1 (natural language input with AI parsing), Mode 2 (structured condition builder), Mode 3 (JSON API). All modes SHALL produce the same dual-format output (natural language + structured JSON).

#### Scenario: Create rule via natural language
- **WHEN** user inputs "当订单金额超过10万且优先级为紧急时，审批级别设为总监"
- **THEN** the LLM parses this into: condition_nl, condition_structured ({and: [{field: "order.amount", op: "gt", value: 100000}, {field: "order.priority", op: "eq", value: "urgent"}]}), action_nl, action_structured ({set: {approval_level: "director"}}), and displays a preview for user confirmation

#### Scenario: Create rule via structured builder
- **WHEN** user uses drop-down fields to build condition "order.amount > 100000" and action "approval_level = director"
- **THEN** the system generates both structured JSON and a natural language description "当订单金额超过10万时，审批级别设为总监"

#### Scenario: Create rule via API
- **WHEN** an AI application developer POSTs a rule with structured condition and action JSON
- **THEN** the system stores both the provided structured form and an auto-generated natural language description

### Requirement: Rule preview and confirmation
Before saving, the system SHALL display a preview showing the natural language explanation of the parsed rule. User SHALL confirm, edit, or reject before save.

#### Scenario: Preview and confirm rule
- **WHEN** user inputs a natural language rule
- **THEN** the system shows "系统理解: 当 订单金额 > 10万 且 订单优先级 = 紧急 则 审批级别 → 总监" and "[确认保存] [重新输入]" buttons

#### Scenario: Edit parsed rule
- **WHEN** user clicks "✏ 点此修改" on the preview
- **THEN** the system opens the structured condition builder pre-filled with the parsed values

### Requirement: Rule-to-entity association
Each rule SHALL be associated with one or more entity types (through APPLIES_TO relationship in Neo4j). The system SHALL infer the association from the rule's condition fields.

#### Scenario: Auto-associate rule to entity
- **WHEN** user creates a rule with condition referencing "order.amount"
- **THEN** the system automatically links the rule to entity type "Order" in Neo4j

### Requirement: Rule lifecycle states
Each rule SHALL have a lifecycle state: draft → validating → active → deprecated. Rules in "validating" state SHALL trigger async conflict detection. Only "active" rules SHALL be used in reasoning.

#### Scenario: Publish rule after validation
- **WHEN** user changes rule state from "draft" to "active"
- **THEN** the system transitions to "validating", runs async conflict detection, and if no conflicts are found, transitions to "active"

### Requirement: Rule conflict detection
The system SHALL detect potential conflicts between rules with overlapping conditions and conflicting conclusions. Conflict results SHALL be displayed in the notification panel.

#### Scenario: Detect conflicting rules
- **WHEN** rule A states "amount > 100000 → director approval" and rule B states "all orders → auto approve"
- **THEN** the system flags a potential conflict for orders where amount > 100000

### Requirement: Rule priority and specificity
Rules SHALL have a numeric priority field and calculated specificity. When multiple rules match, the highest priority or most specific rule SHALL take precedence. LLM SHALL explain which rule was chosen.

#### Scenario: Rule ordering by priority
- **WHEN** two rules match an order, one with priority 1 and one with priority 10
- **THEN** the rule with priority 1 (higher priority) takes precedence
