## Why

The platform has no OpenAPI specification, no Docker image, no client SDK examples, no monitoring endpoints, and no structured documentation beyond code comments. Teams adopting the platform must reverse-engineer the API from the codebase, manually configure dependencies, and guess at deploy-time parameters. This raises adoption friction and operational risk.

## What Changes

- **OpenAPI / Swagger**: Add `Swashbuckle` / `Microsoft.AspNetCore.OpenApi` for automatic OpenAPI doc generation at `/openapi/v1.json` and Swagger UI at `/swagger`.
- **Docker containerization**: `Dockerfile` (multi-stage, .NET 10 publish + runtime) and `docker-compose.yml` (app + Neo4j 5.x + optional LLM proxy).
- **MCP Agent SDK samples**: Python (`mcp_client.py`) and JavaScript (`mcp_client.mjs`) example scripts showing tool discovery + invocation.
- **Health check & monitoring**: `GET /api/health` extended with readiness/liveness probes, dependency status (Neo4j, LLM), version info, and uptime. `/api/metrics` Prometheus endpoint.
- **Platform documentation**: `README.md` rewrite with architecture overview, setup guide, configuration reference, API reference table, MCP tool list, and upgrade notes.

## Capabilities

### New Capabilities
- `openapi-spec`: Automatic OpenAPI 3.1 document generation with Swagger UI
- `docker-deployment`: Containerized deployment with Docker Compose
- `agent-sdk-samples`: Example MCP client scripts in Python and JavaScript
- `monitoring-health`: Extended health checks + Prometheus metrics
- `platform-docs`: Comprehensive README, configuration reference, upgrade guide

### Modified Capabilities
- *(none — documentation and ops changes are additive)*

## Impact

- **Code**:
  - `Program.cs` — add `AddOpenApi()` / `MapOpenApi()` + health endpoint expansion + Prometheus metrics
  - `docker-compose.yml` — new file at repo root
  - `Dockerfile` — new file at repo root
  - `samples/mcp-client-python/main.py` — new file
  - `samples/mcp-client-js/main.mjs` — new file
  - `README.md` — rewrite
- **Dependencies**: NuGet `Microsoft.AspNetCore.OpenApi` / `Swashbuckle.AspNetCore` (or `OpenApi` built into .NET 10); `prometheus-net.AspNetCore` for metrics
- **Configuration**: No new config sections (existing configs are documented)
