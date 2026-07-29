## 1. OpenAPI / Swagger

- [ ] 1.1 Add `Microsoft.AspNetCore.OpenApi` NuGet (if not built-in to .NET 10) and `Swashbuckle.AspNetCore.SwaggerUI` NuGet
- [ ] 1.2 Call `builder.Services.AddOpenApi()` in `Program.cs`
- [ ] 1.3 Add `app.MapOpenApi()` to expose `/openapi/v1.json`
- [ ] 1.4 Add Swagger UI middleware serving from `/swagger` (CDN-based, no server rendering)
- [ ] 1.5 Audit all `Results.Ok(anonymous)` endpoints and replace with named DTOs for complete schema generation
- [ ] 1.6 Verify `/openapi/v1.json` returns valid 3.1 spec and `/swagger` renders UI

## 2. Docker

- [ ] 2.1 Create `Dockerfile` at repo root with multi-stage build: SDK 10.0 publish → ASP.NET 10.0 runtime, expose port 5000, HEALTHCHECK `curl --fail http://localhost:5000/api/health`
- [ ] 2.2 Create `docker-compose.yml` with `neo4j` service (neo4j:5-community, ports 7687:7687, env for APOC, volume for data) and `app` service (build ., ports 5000:5000, depends_on neo4j, env vars)
- [ ] 2.3 Create `.dockerignore` for `bin/`, `obj/`, `node_modules/`
- [ ] 2.4 Verify `docker compose up` starts both services and `/api/health` returns healthy from the container

## 3. MCP Client Samples

- [ ] 3.1 Create `samples/mcp-client-python/main.py` — uses `mcp` PyPI client library (or raw `httpx` SSE connection) to discover tools, invoke `ontology_reason`, and print result
- [ ] 3.2 Create `samples/mcp-client-python/requirements.txt`
- [ ] 3.3 Create `samples/mcp-client-js/main.mjs` — uses Node.js native `EventSource` or `fetch` to connect to SSE MCP, discover tools, invoke `ontology.get_entities`, print results
- [ ] 3.4 Create `samples/mcp-client-js/package.json`
- [ ] 3.5 Add README section pointing to sample scripts with usage instructions

## 4. Health & Monitoring

- [ ] 4.1 Create `GET /api/health` endpoint returning `{ status, version, uptime, dependencies }` — check Neo4j via `Neo4jService.RunAsync("RETURN 1")`, LLM via a short embedding call, audit via file write probe
- [ ] 4.2 Add `prometheus-net.AspNetCore` NuGet
- [ ] 4.3 Call `app.UseHttpMetrics()` to capture HTTP request counters and durations
- [ ] 4.4 Add `app.MapMetrics("/api/metrics")` exposing Prometheus-format text
- [ ] 4.5 Add custom counters for reasoning calls, cache hits/misses, drift checks, notification counts via `Metrics.CreateCounter`
- [ ] 4.6 Verify `/api/metrics` returns well-formed Prometheus text

## 5. Documentation

- [ ] 5.1 Rewrite `README.md` with: project title + tagline, architecture (Mermaid diagram), quick start (clone → config → run), configuration reference table, REST API table, MCP tools table with 15 (or 16) entries, Docker deployment guide, upgrade notes, contributing guide
- [ ] 5.2 Create `docs/configuration.md` with detailed description of each `appsettings.json` section
- [ ] 5.3 Create `docs/mcp-tools.md` with per-tool documentation (name, parameters, return shape, example)
- [ ] 5.4 Create `docs/deployment.md` with Docker, environment variables, Neo4j setup, reverse proxy (nginx/caddy) example

## 6. Verification

- [ ] 6.1 `dotnet build` — 0 errors, 0 warnings
- [ ] 6.2 `docker compose build` — builds successfully without errors
- [ ] 6.3 Python MCP sample script runs successfully against running platform
- [ ] 6.4 JS MCP sample script runs successfully against running platform
- [ ] 6.5 `/api/health` and `/api/metrics` return correct data
- [ ] 6.6 README renders correctly on GitHub (verify Mermaid diagram)
