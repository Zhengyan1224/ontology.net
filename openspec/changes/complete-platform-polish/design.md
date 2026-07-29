## Context

Platform has 16 MCP tools, 5 DB scanners, streaming reasoning, semantic cache, depth profiles, live queries, and event system. No frontend, no operational tooling, no observability.

## Goals / Non-Goals

**Goals:**
- SPA frontend for ontology CRUD, reasoning, datasource management, MCP tool testing
- API reference docs, deployment guide, run scripts, Docker Compose
- Structured JSON logging, enhanced health checks, Prometheus metrics, OpenTelemetry tracing

**Non-Goals:**
- Authentication/authorization (deferred)
- Multi-tenant frontend
- Full test coverage for frontend
- Production-grade Docker orchestration (K8s)

## Decisions

1. **Frontend: Vanilla HTML/CSS/JS served from ASP.NET Core `wwwroot/`** — avoids build toolchain, SPA framework dependency, and bundler complexity. Uses `app.MapFallbackToFile("index.html")` already in place. HTMX-like approach with fetch() for API calls.

2. **API docs: Static Markdown in `docs/api/`** — hand-written, grouped by domain (ontology, reasoning, datasources, MCP, system). Redoc/ SwaggerUI would add dependency; markdown is version-controllable and renders natively on GitHub.

3. **Docker: Single `Dockerfile` + `docker-compose.yml`** — ASP.NET app + Neo4j. Environment variables for config override. No separate reverse proxy in MVP.

4. **Structured logging: `Serilog.AspNetCore`** — de facto standard for .NET, supports JSON formatting out of the box, file sinks, and easy OpenTelemetry integration.

5. **Health checks: `Microsoft.Extensions.Diagnostics.HealthChecks`** — built-in ASP.NET Core middleware. Add Neo4j connectivity check, LLM endpoint check, audit storage writability check.

6. **Metrics: `prometheus-net.AspNetCore`** — lightweight, exposes `/metrics` endpoint for Prometheus scraping. Track request count, duration, reasoning calls, cache hits/misses.

7. **Tracing: `OpenTelemetry`** — with OTLP exporter. Instrument ASP.NET Core requests, HTTP client calls, Neo4j queries. Configurable endpoint via environment variable.

## Risks / Trade-offs

- Vanilla frontend = more manual DOM work vs React/Vue productivity → Acceptable for admin panel scope; no complex state management needed
- No auth on frontend = anyone with network access can use it → Documented as out-of-scope; add note in deployment guide for reverse proxy auth
- Serilog + Prometheus + OpenTelemetry = dependency weight → All three are well-known and coexist in the ASP.NET ecosystem; negligible startup impact
