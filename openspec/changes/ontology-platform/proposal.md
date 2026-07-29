## Why

Enterprise AI applications lack structured business knowledge — LLMs suffer from hallucinations, cannot reliably execute business rules, and have no way to ground decisions in the organization's actual entity definitions, relationships, and constraints. Current ontology solutions rely on heavyweight formal languages (OWL/RDF) and manual modeling, making adoption prohibitive. The opportunity is to build a lightweight, AI-native ontology platform that combines semi-automated ontology construction, LLM-as-Reasoner, and MCP-based integration to give enterprise agents trustworthy business knowledge and decision capabilities.

## What Changes

This change introduces a complete ontology intelligence platform from scratch:

- **Core semantic model**: Lightweight property graph + natural language definitions (no OWL/RDF/SHACL)
- **Semi-automated ontology builder**: LLM suggests entity types, relationships, and rules from data sources; domain experts confirm and refine
- **LLM-as-Reasoner**: Context retrieval (vector + graph traversal) feeds ontology context to LLM for business decisions
- **Business rule engine**: Three-mode editor (natural language, structured, API), dual storage (NL + structured), conflict detection
- **Action notification**: Decision output via HTTP callback to business systems (platform decides, business systems execute)
- **MCP Server**: 10 Tools exposing ontology query, reasoning, execution notification, validation, and audit capabilities
- **Consistency & lifecycle**: Real-time Cypher structural checks, async LLM semantic contradiction detection, version management (snapshot + diff), concept drift detection against source schemas
- **Audit & confidence**: Three-dimensional confidence scoring (reasoning × rule-support × data-freshness), full audit trail per decision

## Capabilities

### New Capabilities

- `ontology-modeling`: Lightweight semantic model definition (entity types, relationships, attributes with natural language descriptions), graph visualization browser, version management (Git-style snapshots + diffs in Neo4j)
- `semi-auto-building`: Connector-based data source scanning (database schemas, APIs, documents), LLM-suggested entity/relationship/rule candidates, human confirmation workflow
- `rule-management`: Three-mode rule editor (natural language → structured dual storage), rule-to-entity association, priority/specificity ordering, lifecycle states (draft → validating → active → deprecated)
- `context-reasoning`: Ontology context retrieval pipeline (vector embedding → entity entry → graph traversal → context assembly), LLM-as-Reasoner with chain-of-thought, three-dimensional confidence scoring
- `action-notification`: Decision output format standardization, HTTP callback dispatch with retry, feedback endpoint for business systems to report execution results back
- `mcp-server`: MCP protocol server with 10 Tools covering entity/instance query, reasoning, validation, action notification, explain/audit
- `consistency-audit`: Real-time Cypher structural checks (cycles, dangling refs, duplicates), async LLM semantic contradiction detection, rule conflict analysis, full audit logging with traceability

### Modified Capabilities

None — this is a greenfield platform.

## Impact

- New .NET 10 project with HTML/CSS/JS frontend
- Neo4j 5.x+ as primary data store (graph + vector index)
- External LLM API dependency (OpenAI-compatible)
- HTTP callback integration with existing business systems
- No existing code modified — entirely new codebase
