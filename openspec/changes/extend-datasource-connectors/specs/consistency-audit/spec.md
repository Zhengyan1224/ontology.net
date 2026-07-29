## MODIFIED Requirements

### Requirement: Real-time structural consistency checks
Before saving any ontology change, the system SHALL run Cypher-based structural checks: cycle detection in type hierarchy, dangling references (rules/relationships referencing non-existent entity types), duplicate names, orphaned nodes, and attribute type conflicts. Write SHALL be rejected if any structural check fails.

#### Scenario: Reject circular hierarchy
- **WHEN** user attempts to set entity type A as subtype of B where B is already a subtype of A
- **THEN** the system rejects the change with error "检测到循环继承: A → B → A"

#### Scenario: Reject dangling rule reference
- **WHEN** user attempts to save a rule referencing entity type "NonExistentType"
- **THEN** the system rejects with error "规则引用了不存在的实体类型: NonExistentType"

#### Scenario: Detect duplicate entity type name
- **WHEN** user attempts to create entity type "Order" but it already exists
- **THEN** the system rejects with error "实体类型 'Order' 已存在"

### Requirement: Async semantic contradiction detection
After ontology changes are saved, the system SHALL asynchronously run LLM-based semantic contradiction detection. Only changed entity/relationship descriptions SHALL be compared against peers in the same domain group. Results SHALL appear in the notification panel.

#### Scenario: Detect semantic contradiction
- **WHEN** entity "VIP客户" is described as "高价值个人客户" and "个人客户" is described as "所有个人客户" without a subtype relationship
- **THEN** the async check flags a potential contradiction: "VIP客户" appears to be a subset of "个人客户" but no relationship is defined

### Requirement: Rule conflict analysis
After a rule is created or modified, the system SHALL asynchronously analyze it against all other active rules for potential conflicts. Rules with overlapping conditions and conflicting conclusions SHALL be flagged.

#### Scenario: Detect rule conflict
- **WHEN** new rule "金额>10万 → 总监审批" is saved and existing rule "所有订单 → 自动通过" is active
- **THEN** the system flags conflict: "规则在订单金额>10万的条件上有交集，但结论冲突 (总监审批 vs 自动通过)"

### Requirement: Audit logging
Every call to `ontology.reason` SHALL produce a full audit record including: timestamp, agent_id, question, ontology context used, input data, reasoning chain, raw LLM output, confidence scores, final decision, and callback status. Audit records SHALL be stored in append-only log storage (not Neo4j).

#### Scenario: Record audit log
- **WHEN** an agent calls ontology.reason and receives a decision
- **THEN** a complete audit record is written to the audit log with all fields populated

#### Scenario: Retrieve audit record
- **WHEN** user or agent calls ontology.explain({ execution_id: "dec-..." })
- **THEN** the complete audit record is returned from the audit log store

### Requirement: Notification panel
The system SHALL provide a notification panel displaying consistency issues: structural errors (blocked writes), semantic contradictions, rule conflicts, and drift detection results. Each notification SHALL include severity, description, timestamp, and action link.

#### Scenario: Display consistency warnings
- **WHEN** async checks detect issues
- **THEN** notifications appear in the panel with severity badges

### Requirement: Concept drift detection schedule (extended)
The system SHALL periodically (configurable interval, default daily) compare connected database schemas against the current ontology model for tables, views (if `ScanViews` enabled), and stored procedures (if `ScanProcedures` enabled). Differences SHALL be reported as drift notifications.

#### Scenario: Schedule drift check (extended)
- **WHEN** the scheduled drift check runs and finds a new column in a mapped table
- **THEN** a notification is created: "检测到可能的术语漂移: orders.risk_level 未在本体中映射"

#### Scenario: Drift detection includes views
- **WHEN** the scheduled drift check runs with `ScanViews: true` and a view column changes
- **THEN** drift notifications include view-level drift alongside table-level drift

#### Scenario: Drift detection includes procedures
- **WHEN** the scheduled drift check runs with `ScanProcedures: true` and a stored procedure signature changes
- **THEN** drift notifications include procedure-level drift

### Requirement: Notification for plugin reload
The system SHALL emit a notification when scanner plugins are reloaded successfully or when one or more plugins fail to load.

#### Scenario: Plugin reload success notification
- **WHEN** `POST /api/datasources/plugins/reload` succeeds with N registered plugin scanners
- **THEN** a notification with severity `info` and category `plugin` is created: "已重新加载 {N} 个扫描器插件"

#### Scenario: Plugin reload partial failure notification
- **WHEN** one plugin DLL fails to load during reload
- **THEN** a notification with severity `warning` and category `plugin` is created with the error detail
