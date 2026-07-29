# Architecture

## System Overview

```
┌─────────────┐     ┌──────────────────┐     ┌─────────┐
│  Browser /   │────▶│  ASP.NET Core    │────▶│  Neo4j  │
│  MCP Client  │     │  Ontology API    │     │  Graph  │
└─────────────┘     │                  │     └─────────┘
                    │  ┌────────────┐  │
                    │  │ LLM-as-    │  │     ┌─────────┐
                    │  │ Reasoner   │──│────▶│  LLM    │
                    │  └────────────┘  │     │  API    │
                    │  ┌────────────┐  │     └─────────┘
                    │  │ Scanner    │  │
                    │  │ Registry   │──│────▶ DBs
                    │  └────────────┘  │
                    │  ┌────────────┐  │
                    │  │ Audit Log  │  │
                    │  └────────────┘  │
                    └──────────────────┘
```

## Components

- **Ontology API**: REST endpoints for CRUD, reasoning, datasources, callbacks, MCP
- **MCP Server**: SSE-based Model Context Protocol server exposing 16 tools
- **Reasoning Engine**: LLM-powered reasoning with context retrieval, confidence scoring, streaming
- **Schema Scanner**: Pluggable scanners for 5 DB providers (PostgreSQL, MySQL, SQL Server, Oracle, MongoDB)
- **Drift Detection**: Background worker that periodically compares DB schemas against ontology
- **Semantic Cache**: In-memory cache with cosine-similarity matching for repeated reasoning questions
- **Event Bus**: Channel-based domain event system with TTL subscriptions
- **Audit Service**: Append-only JSONL audit log
- **Versioning**: Git-style ontology snapshots stored in Neo4j

## Data Flow (Reasoning Request)

1. Client sends `POST /api/reason` with question
2. `ReasoningService` retrieves context from Neo4j (entities, relationships, rules)
3. Optionally executes live queries against registered datasources
4. Checks semantic cache (skip if `cache_bypass=true`)
5. Routes to appropriate LLM model via `ModelRouter`
6. Renders prompt (optionally using `PromptTemplateService`)
7. Calls LLM API, deserializes structured response
8. Calculates 3-dimensional confidence (reasoning × rules × freshness)
9. Publishes `DomainEvent` via event bus
10. Dispatches callbacks to registered targets
11. Records audit entry
12. Returns `DecisionResult` to client
