## 1. Frontend: Static Skeleton & Dashboard

- [x] 1.1 Create `wwwroot/index.html` with responsive layout shell (sidebar nav + content area)
- [x] 1.2 Create `wwwroot/css/site.css` with styling for dashboard cards, tables, forms, graph area
- [x] 1.3 Create `wwwroot/js/app.js` with SPA routing (hash-based: `#entities`, `#reason`, `#datasources`, `#graph`, `#mcp`)
- [x] 1.4 Build dashboard page: fetch `/api/health`, display status cards (Neo4j, LLM, Audit)
- [x] 1.5 Wire up navigation between all pages

## 2. Frontend: Entity Browser

- [x] 2.1 Build entity list page: fetch entities via `/api/entities` or MCP tool, render sortable table
- [x] 2.2 Build entity detail view: fetch single entity info, display attributes + relationships + rules
- [x] 2.3 Add search/filter bar on entity list

## 3. Frontend: Reasoning Console

- [x] 3.1 Build reasoning page: textarea input + "Reason" button + non-streaming result display
- [x] 3.2 Add streaming mode: toggle switch, connect to SSE endpoint, display tokens as they arrive
- [x] 3.3 Add depth selector (fast/standard/deep) and cache bypass toggle
- [x] 3.4 Show confidence meter, reasoning chain timeline, and actions list in result panel

## 4. Frontend: Datasource Manager

- [x] 4.1 Build datasource list page: fetch from `/api/datasources`, display table with provider badge
- [x] 4.2 Build add-datasource form: provider dropdown, name + connection string inputs, submit POST
- [x] 4.3 Add scan button per datasource: POST to scan endpoint, display results inline
- [x] 4.4 Add delete button per datasource with confirmation

## 5. Frontend: Graph Visualization & MCP Playground

- [x] 5.1 Build ontology graph page: fetch entities and relationships, render with Canvas 2D
- [x] 5.2 Add node hover/click to show entity name and description tooltip
- [x] 5.3 Build MCP playground: tool dropdown (from MCP list), dynamic parameter inputs, execute and display result
- [x] 5.4 Add notification toast component for global feedback (scan complete, error, etc.)

## 6. Documentation

- [x] 6.1 Create `docs/README.md` with doc structure overview
- [x] 6.2 Create `docs/api/README.md` with endpoint table of contents
- [x] 6.3 Create `docs/api/reason.md`: POST /api/reason and GET /api/reason/stream
- [x] 6.4 Create `docs/api/ontology.md`: entity/relationship/rule CRUD endpoints
- [x] 6.5 Create `docs/api/datasources.md`: datasource registration, scan, drift endpoints
- [x] 6.6 Create `docs/api/mcp.md`: MCP SSE endpoint and available tools
- [x] 6.7 Create `docs/api/system.md`: health, feedback, audit endpoints
- [x] 6.8 Create `docs/architecture.md`: system components, data flow, design decisions
- [x] 6.9 Create `docs/deployment.md`: prerequisites, env vars, Docker Compose, Neo4j setup
- [x] 6.10 Create `docs/runbook.md`: startup, troubleshooting, log locations, restart procedures

## 7. Operations: Docker & Scripts

- [x] 7.1 Create `Dockerfile` for ASP.NET application (multi-stage build)
- [x] 7.2 Create `docker-compose.yml` with API + Neo4j services
- [x] 7.3 Create `scripts/run-dev.ps1` (start Neo4j Docker + dotnet run)
- [x] 7.4 Create `scripts/run-prod.ps1` (docker compose up)
- [x] 7.5 Create `scripts/run-dev.sh` and `scripts/run-prod.sh` (Unix equivalents)
- [x] 7.6 Create `.dockerignore` and `.env.example`

## 8. Observability: Structured Logging

- [x] 8.1 Add `Serilog.AspNetCore` NuGet package
- [x] 8.2 Configure Serilog in `Program.cs`: write to console with JSON formatter, include minimum level from config
- [x] 8.3 Replace `ILogger<T>` usage throughout with Serilog property enrichment (request path, duration, etc.)
- [x] 8.4 Add audit log structured fields (decision_id, confidence, model used) to reasoning log events

## 9. Observability: Health Checks

- [x] 9.1 Add `Microsoft.Extensions.Diagnostics.HealthChecks` package
- [x] 9.2 Implement `Neo4jHealthCheck` — runs `MATCH (n) RETURN count(n) LIMIT 1` Neo4j query
- [x] 9.3 Implement `LlmHealthCheck` — sends lightweight request to LLM endpoint
- [x] 9.4 Implement `AuditStorageHealthCheck` — checks audit log directory write permission
- [x] 9.5 Register health checks in DI and map `GET /api/health` to detailed response
- [x] 9.6 Update existing health endpoint test in `E2EIntegrationTests.cs`

## 10. Observability: Metrics & Tracing

- [x] 10.1 Add `prometheus-net.AspNetCore` NuGet package
- [x] 10.2 Configure Prometheus metrics in `Program.cs`: map `/metrics` endpoint, register HTTP request counters and duration histograms
- [x] 10.3 Add custom metrics: `reasoning_calls_total`, `cache_hits_total`, `cache_misses_total`
- [x] 10.4 Add `OpenTelemetry.Extensions.Hosting` NuGet package
- [x] 10.5 Configure OpenTelemetry tracing with ASP.NET Core instrumentation and OTLP exporter
- [x] 10.6 Add HTTP client instrumentation for LLM calls and Neo4j query tracing

## 11. Build & Test

- [x] 11.1 Run `dotnet build` — 0 errors
- [x] 11.2 Run full test suite — 33 passed, 1 skipped (pre-existing)
- [ ] 11.3 Verify frontend loads at `/` on dev server *(manual)*
- [ ] 11.4 Verify `/api/health` returns component-level status *(manual)*
- [ ] 11.5 Verify `/metrics` returns Prometheus-formatted output *(manual)*
