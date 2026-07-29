## 1. Project Setup

- [x] 1.1 Create .NET 10 ASP.NET Core Minimal API project with solution structure
- [x] 1.2 Configure Neo4j.Driver connection and dependency injection
- [x] 1.3 Configure LLM client abstraction (OpenAI-compatible API)
- [x] 1.4 Configure audit log storage (file or lightweight embeddable store)
- [x] 1.5 Set up static file serving for HTML/CSS/JS frontend

## 2. Neo4j Data Schema & Repository Layer

- [x] 2.1 Define Neo4j node labels and relationship types for ontology model (EntityType, Relationship, Attribute, BusinessRule, Action, Version)
- [x] 2.2 Create repository base class with common Cypher operations (Neo4jService)
- [x] 2.3 Implement EntityTypeRepository (CRUD + vector embedding on save)
- [x] 2.4 Implement RelationshipRepository (CRUD with source/target validation)
- [x] 2.5 Implement InstanceRepository (CRUD + filtering for ontology instances)

## 3. Ontology Modeling API & UI

- [x] 3.1 Implement EntityType CRUD endpoints (GET/POST/PUT/DELETE /api/entity-types)
- [x] 3.2 Implement Relationship CRUD endpoints (GET/POST/PUT/DELETE /api/relationships)
- [x] 3.3 Implement Attribute management endpoints
- [x] 3.4 Build ontology graph visualization page using vis-network
- [x] 3.5 Build entity type detail/edit page with attribute and relationship management

## 4. Real-time Consistency Checks

- [x] 4.1 Implement Cypher structural check: cycle detection in type hierarchy
- [x] 4.2 Implement Cypher structural check: dangling reference detection
- [x] 4.3 Implement Cypher structural check: duplicate name detection
- [x] 4.4 Implement Cypher structural check: orphaned node detection
- [x] 4.5 Integrate checks into write pipeline (block on failure, return error)

## 5. Rule Management

- [x] 5.1 Implement RuleRepository (CRUD, dual storage: nl + structured JSON)
- [x] 5.2 Implement rule-to-entity association (APPLIES_TO relationship)
- [x] 5.3 Implement Mode 1 rule editor: natural language input → preview → confirm (UI)
- [x] 5.4 Implement Mode 2 rule editor: structured condition builder (UI)
- [x] 5.5 Implement Mode 3: REST API for rule CRUD with JSON body
- [x] 5.6 Implement rule lifecycle state machine (draft → validating → active → deprecated)
- [x] 5.7 Implement rule priority and specificity calculation
- [x] 5.8 Implement rule conflict detection (LLM-based, async in ConsistencyChecker)
- [x] 5.9 Build rule management page combining all three modes

## 6. Context Retrieval Pipeline

- [x] 6.1 Implement vector embedding generation on entity type save (via ContextRetrievalService)
- [x] 6.2 Configure Neo4j 5.x vector index for entity type descriptions
- [x] 6.3 Implement Phase 1: vector search for natural language → entry point mapping
- [x] 6.4 Implement Phase 2: graph traversal from entry point(s) to expand related ontology context
- [x] 6.5 Implement context assembly: merge retrieved schema definitions, relationships, and rules into structured context

## 7. LLM Reasoning

- [x] 7.1 Implement LLM provider abstraction (ILlmService + OpenAiLlmService)
- [x] 7.2 Implement reasoning pipeline: question → context retrieval → prompt assembly → LLM invocation → structured output parsing
- [x] 7.3 Implement reasoning confidence scoring (LLM self-assessment)
- [x] 7.4 Implement rule support confidence
- [x] 7.5 Implement data freshness confidence
- [x] 7.6 Implement confidence threshold enforcement and level classification
- [x] 7.7 Create ontology.reason API endpoint (/api/reason)

## 8. Semi-auto Builder

- [x] 8.1 Implement database connector abstraction (TableSchema connector in SemiAutoBuilderService)
- [x] 8.2 Implement schema scanner model (TableSchema, ColumnSchema, ForeignKey)
- [x] 8.3 Implement LLM-based entity type suggestion from scanned schema
- [x] 8.4 Implement LLM-based relationship suggestion from foreign keys and LLM analysis
- [x] 8.5 Build human confirmation UI (suggestion list with accept/edit/reject)
- [x] 8.6 Implement concept drift detection: periodic re-scan + diff against current ontology
- [x] 8.7 Build drift notification display in health panel

## 9. Action Notification

- [x] 9.1 Implement Action/Connection type models (BusinessAction model)
- [x] 9.2 Implement standardized decision output format with actions array (DecisionResult model)
- [x] 9.3 Implement HTTP callback dispatcher with retry (3 attempts, exponential backoff)
- [x] 9.4 Implement idempotency via decision_id in callback requests
- [x] 9.5 Implement ontology.feedback endpoint (POST /api/feedback)

## 10. MCP Server

- [x] 10.1 Set up MCP server with pure Tool mode (no Resources)
- [x] 10.2 Implement ontology.get_entities tool
- [x] 10.3 Implement ontology.get_entity tool (full details with attributes, relationships, rules)
- [x] 10.4 Implement ontology.get_relationships tool
- [x] 10.5 Implement ontology.get_rules tool (with entity filter)
- [x] 10.6 Implement ontology.get_instances tool (with type filter)
- [x] 10.7 Implement ontology.get_instance tool (by type + id)
- [x] 10.8 Implement ontology.reason tool (wraps reasoning pipeline)
- [x] 10.9 Implement ontology.validate tool (check decision against rules)
- [x] 10.10 Implement ontology.explain tool (retrieve audit log)

## 11. Version Management

- [x] 11.1 Implement version snapshot creation (serialize current ontology to Neo4j snapshot node)
- [x] 11.2 Implement version diff recording (ADD/MODIFY/DEPRECATE change records between snapshots)
- [x] 11.3 Implement version list and detail endpoints
- [x] 11.4 Implement rollback: restore ontology from historical snapshot
- [x] 11.5 Build version timeline UI in the health page

## 12. Audit Logging

- [x] 12.1 Implement audit log writer (append-only, JSONL format)
- [x] 12.2 Implement audit log reader (by decision_id or time range)
- [x] 12.3 Record full decision context in audit log on every ontology.reason call
- [x] 12.4 Build audit trail viewer UI (via /api/audit/{decisionId})

## 13. Notification Panel

- [x] 13.1 Implement notification repository (in-memory, ConcurrentBag)
- [x] 13.2 Implement notification severity levels and categorization
- [x] 13.3 Build notification panel UI (sidebar with severity badges)

## 14. Integration & Polish

- [x] 14.1 Wire up async semantic contradiction check into rule/entity save pipeline
- [x] 14.2 Wire up concept drift detection (via SemiAutoBuilderService.DetectDriftAsync)
- [x] 14.3 Build health dashboard UI: version timeline, notification summary
- [x] 14.4 End-to-end integration test: scan schema → confirm entities → create rules → reason → callback
