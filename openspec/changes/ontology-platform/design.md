## Context

The ontology intelligence platform is a greenfield system that provides enterprise agents with structured business knowledge and decision-making capabilities. It uses a lightweight semantic model (property graph + natural language definitions) instead of traditional OWL/RDF, and LLM-as-Reasoner instead of formal reasoners. The platform connects to existing business databases for schema-aware ontology building and sends decisions via HTTP callback (platform decides, business systems execute).

Key constraints: .NET 10, Neo4j 5.x+, no OWL/RDF/SHACL, single-binary deployment, pure Tool-mode MCP (no Resources).

## Goals / Non-Goals

**Goals:**
- Lightweight semantic model storage and querying in Neo4j (entity types, relationships, attributes, rules)
- Semi-automated ontology construction from database schemas (LLM suggests, human confirms)
- LLM-based reasoning grounded in ontology context (vector + graph retrieval)
- Business rule management with natural language input and structured dual storage
- Decision output via HTTP callback to business systems (return `{action, params, entity_id}`)
- MCP Server with 10 Tools for agent integration
- Three-dimensional confidence scoring (reasoning confidence × rule support × data freshness)
- Full audit trail per decision, stored independently (log storage)
- Real-time Cypher structural checks at write time, async LLM consistency checks in background
- Git-style version management (snapshots + diffs stored in Neo4j)
- Concept drift detection via periodic source schema comparison

**Non-Goals:**
- No formal OWL/RDF/SHACL support or reasoning
- No direct write to business databases (decisions only, not execution)
- No complex workflow engine (simple action lists only)
- No real-time streaming data ingestion
- No multi-ontology federation (single ontology per deployment initially)

## Decisions

### D1: Lightweight semantic model over OWL/RDF

Ontology concepts (entity types, relationships, attributes, rules) stored as labeled nodes and edges in Neo4j with natural language descriptions on each node. No OWL axioms, no SHACL shapes. Reasoning delegated entirely to LLM with ontology context injected via prompt.

Rationale: Eliminates ontology engineering barrier for business experts. LLM reasoning with natural language definitions is sufficient for the target use cases (business decisions, not formal theorem proving).

### D2: LLM-as-Reasoner with retrieval-augmented context

Reasoning pipeline: user question → vector search (entity type embedding) → graph traversal (expand related entities, relationships, rules) → context assembly → LLM inference → structured output + confidence score.

Rationale: Pure LLM without context lacks domain grounding; full graph traversal without vector entry point cannot map natural language to graph concepts. Hybrid approach is necessary.

### D3: Neo4j for both graph storage and vector index

Entity type/relationship/rule descriptions embedded and stored as vector properties on their Neo4j nodes (Neo4j 5.x native vector index). Entity entry point retrieval and graph expansion in the same query language (Cypher).

Rationale: Single storage eliminates sync complexity between vector DB and graph DB. Neo4j 5.x vector index is sufficient for ontology-scale data (hundreds to low thousands of entity types). No need for dedicated vector database.

### D4: Natural language → structured dual storage for rules

Each rule stores both `condition_nl`/`action_nl` (user-facing natural language) and `condition_structured`/`action_structured` (machine-readable JSON). User inputs via natural language (Mode 1) → LLM parses to structured → user confirms preview → both persisted.

Rationale: Structured form enables deterministic conflict detection and rule matching. Natural form enables LLM consumption and human readability. Neither alone satisfies both requirements.

### D5: HTTP callback for action notification (not message queue)

`ontology.reason()` outputs structured decision with action list; platform POSTs to pre-registered business system callback URL. Business system executes and calls back `ontology.feedback()` to update instance state.

Rationale: Avoid message queue deployment complexity for single-binary goal. HTTP callback is sufficient for the expected throughput (decision-level, not event-streaming). Retry + idempotency key handles transient failures.

### D6: Three consistency layers (real-time + async + periodic)

- **Real-time (Cypher)**: Structural checks (cycles, dangling refs, duplicates, orphans) on every write — sub-millisecond, blocks save if failed.
- **Async (LLM)**: Semantic contradiction detection and rule conflict analysis — runs in background after save, results in notification panel.
- **Periodic (LLM)**: Concept drift detection via source schema comparison — scheduled task, reports differences.

Rationale: Users should not wait for LLM on save. Structural integrity is non-negotiable and checkable deterministically. Semantic issues can surface asynchronously.

### D7: Audit logs stored independently from Neo4j

Audit records (decision_id, timestamp, agent_id, question, context_used, input_data, reasoning_chain, raw_llm_output, confidence scores, final_decision) stored in append-only log storage (file or lightweight document store), not in Neo4j.

Rationale: Audit is append-heavy / read-rare / range-scan-oriented. Mixing with Neo4j (OLTP graph) would create write contention and unnecessary complexity.

### D8: Version management as Neo4j snapshot + diff

Each version is a snapshot node containing serialized ontology state. Diffs between versions stored as separate nodes with ADD/MODIFY/DEPRECATE change records. Active ontology is always the latest version; rollback restores from snapshot.

Rationale: Git-style approach gives clear point-in-time recovery. Storing in Neo4j avoids external versioning infrastructure. Snapshot granularity is at the ontology model level (entity types, relationships, rules), not individual instance data.

### D9: C# with ASP.NET Core Minimal API + pure HTML/CSS/JS frontend

Backend: ASP.NET Core Minimal API for HTTP endpoints, Neo4j.Driver for database access, Semantic Kernel (or direct HTTP) for LLM calls, model-authorized MCP SDK for tool server.
Frontend: Static HTML/CSS/JS files served by ASP.NET Core, vis-network or cytoscape.js for graph visualization, native Fetch API for backend communication.

Rationale: Single-binary deployment (dotnet publish). No npm/Node.js build chain. Strong typing for complex domain model. HTML/CSS/JS avoids framework lock-in while keeping the frontend lightweight.

## Risks / Trade-offs

- **[LLM hallucination in reasoning]** → Mitigated by confidence scoring (three dimensions) + audit trail for traceability. Low-confidence results flagged for human review.
- **[LLM cost at scale]** → Context retrieval minimizes prompt size (only relevant ontology fragment injected). Cache frequent queries. Consider caching vector embeddings locally.
- **[Natural language ambiguity in rules]** → Structured dual storage + user confirmation preview before save. Rule conflict detection catches overlapping conditions.
- **[HTTP callback reliability]** → Retry with exponential backoff (3 attempts). Idempotency via decision_id. Business system can poll `ontology.explain()` for missed notifications.
- **[No formal consistency guarantees]** → Accept trade-off: OWL-level soundness is not achievable without formal reasoner. LLM-driven consistency checks are best-effort but practically sufficient for business decision use cases.
- **[Neo4j vector index scale]** → Ontology-level (hundreds to low thousands of entity types) is well within Neo4j 5.x vector index capacity. Instance-level vector search is intentionally not in scope — instance retrieval uses exact Cypher match by type+id.
- **[Single binary vs modularity]** → Monolithic deployment is simpler for initial version. If scalability becomes a concern, separate MCP Server and Admin API into independent processes in a future version.

## Open Questions

- Embedding model choice for vector index (small local model vs API-based embedding)
- Audit log storage format (JSON file rotation vs SQLite vs lightweight embedded DB)
- LLM provider abstraction layer design (one interface, multiple providers: OpenAI, local, etc.)
- Blazor vs pure HTML/CSS/JS for the frontend — pure JS keeps it lighter but Blazor would allow C# full-stack
