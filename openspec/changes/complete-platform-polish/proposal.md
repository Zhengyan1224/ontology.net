## Why

The ontology platform's core engine (reasoning, scanning, MCP) is complete. Three gaps remain before it's a polished, shippable product: no user-facing interface, no operational documentation or deployment tooling, and no observability for production monitoring.

## What Changes

- **Frontend UI**: Single-page application (HTML/CSS/JS) with admin dashboard, ontology graph visualizer, reasoning console, datasource manager, and MCP playground.
- **Documentation & Operations**: API reference docs, run scripts (development/production), Docker Compose setup, deployment guide, and environment configuration examples.
- **Structured Logging & Observability**: Migrate to structured logging (Serilog), add health check endpoints with detailed component status, expose Prometheus metrics, and add OpenTelemetry tracing instrumentation.

## Capabilities

### New Capabilities
- `frontend-ui`: Browser-based admin interface for managing ontology, running reasoning, monitoring datasources, and testing MCP tools
- `documentation`: API reference, architecture overview, deployment guide, and runbook
- `operations`: Docker Compose setup, environment configuration, CI/CD scripts, and dev/prod run scripts
- `observability`: Structured logging, health checks, Prometheus metrics, and OpenTelemetry tracing

### Modified Capabilities
*(none)*

## Impact

- `src/OntologyPlatform/` — new `wwwroot/` directory for frontend static files, new middleware for metrics/tracing, enhanced health checks
- `docs/` — new documentation directory
- `docker/` — new Docker Compose and Dockerfile
- `scripts/` — run scripts for dev/prod
- New dependencies: Serilog, OpenTelemetry, Prometheus.AspNetCore
