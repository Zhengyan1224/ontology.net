## Context

The platform runs as a .NET 10 ASP.NET Minimal API with static file serving. It has no API documentation, no standardized health endpoints, no container image, and no client samples. The MCP server at `/mcp` is used by AI agents but has no published SDK examples. Neo4j is the only external dependency.

## Goals / Non-Goals

**Goals:**
- OpenAPI 3.1 spec at `/openapi/v1.json` with Swagger UI at `/swagger`
- Dockerfile for .NET 10 runtime image (<200 MB) + docker-compose with Neo4j
- Python and JavaScript MCP client examples
- `GET /api/health` returning dependency status, version, uptime; `GET /api/metrics` Prometheus format
- README with architecture, setup, config, API table, MCP tools, upgrade guide

**Non-Goals:**
- Publishing Docker images to a registry (CI concern, not in scope)
- Generating client SDKs from OpenAPI spec (manual samples cover MCP)
- API versioning (OpenAPI simply documents current state; no v1/v2 split)
- Production monitoring dashboards (Grafana config is future work)

## Decisions

### Decision 1: Use built-in `Microsoft.AspNetCore.OpenApi` (no Swashbuckle)
**Choice**: .NET 10 has `Microsoft.AspNetCore.OpenApi` built-in. `app.MapOpenApi()` generates OpenAPI 3.1 at `/openapi/v1.json`. Swagger UI is served via `Swashbuckle.AspNetCore.SwaggerUI` for the visual explorer (lightweight, ~50 KB).

**Rationale**: Native OpenAPI generation eliminates a heavy dependency. Swagger UI CDN loads from unpkg; no server-side rendering needed.
**Alternatives considered**: `Swashbuckle` end-to-end — heavier; `NSwag` — overkill for a minimal API.

### Decision 2: Single Dockerfile with multi-stage build
**Choice**: Build stage: `mcr.microsoft.com/dotnet/sdk:10.0`. Publish stage: `mcr.microsoft.com/dotnet/aspnet:10.0`. Single `Dockerfile` at repo root.

**Rationale**: Smallest production image (~180 MB ASP.NET runtime). Multi-stage avoids shipping SDK.
**Alternatives considered**: Separate Dockerfiles per project — unnecessary for a single-app solution.

### Decision 3: docker-compose with Neo4j + app
**Choice**: Two services: `neo4j` (neo4j:5-community with volume + env) and `app` (build from Dockerfile, depends on neo4j, exposes 5000/5001). A `docker-compose.override.yml` for local dev with volume mounts.

**Rationale**: Single `docker compose up` gets a running platform.
**Alternatives considered**: Include LLM proxy (e.g., LiteLLM) — nice but increases surface; documented separately.

### Decision 4: Prometheus metrics via `prometheus-net.AspNetCore`
**Choice**: Add `prometheus-net.AspNetCore` NuGet. `app.UseHttpMetrics()`, `app.MapMetrics("/api/metrics")`. Expose counters for reasoning calls, cache hits/misses, drift checks, notification counts.

**Rationale**: Standard .NET Prometheus library; Grafana dashboards can consume directly.
**Alternatives considered**: Custom JSON metrics endpoint — not standards-compatible.

### Decision 5: Health endpoint with dependency probe
**Choice**: `GET /api/health` returns:
```json
{ "status": "healthy", "version": "1.0.0", "uptime": "12h", "dependencies": { "neo4j": "connected", "llm": "reachable", "audit": "writable" } }
```
Neo4j health via `Neo4jService.RunAsync("RETURN 1")`. LLM health via lightweight embedding call. Audit health via file write probe.

**Rationale**: Ready for Kubernetes liveness/readiness probes. Liveness checks just Neo4j; readiness checks all dependencies.
**Alternatives considered**: Separate `/healthz` and `/readyz` endpoints — common pattern but combined is simpler for docker-compose.

## Risks / Trade-offs

- **[OpenAPI spec may miss endpoint changes]** → `MapOpenApi()` auto-generates from route handlers; no manual sync needed. However, endpoints using `Results.Ok(anonymous)` may have incomplete schemas — mitigate by always using DTOs.
- **[Prometheus metrics cardinality]** → No high-cardinality labels; count-only metrics keep cardinality low.
- **[Docker image size]** → Multi-stage keeps runtime image under 200 MB. Alpine-based ASP.NET image available for further reduction (but adds libc compatibility risk).

## Migration Plan

1. Add OpenAPI package, call `AddOpenApi()` + `MapOpenApi()` + Swagger UI middleware.
2. Create `Dockerfile` and `docker-compose.yml`.
3. Create `/api/health` endpoint.
4. Add `prometheus-net.AspNetCore`, configure metrics.
5. Write sample MCP clients in `samples/`.
6. Rewrite `README.md`.
7. Verify: `dotnet build` passes; `docker compose up` runs the app at localhost:5000.

## Open Questions

1. **Exposed ports**: Default 5000 (HTTP) and 5001 (HTTPS) in docker-compose. Decide whether HTTPS is needed in dev (likely not; document how to enable).
2. **Neo4j APOC dependency**: Neo4j 5.x `apoc` plugin needed for vector index. Should be included in docker-compose via `NEO4J_PLUGINS=["apoc"]` env.
