## ADDED Requirements

### Requirement: Structured JSON logging
The system SHALL output structured JSON logs instead of plain text.

#### Scenario: JSON log output
- **WHEN** the application starts and processes a request
- **THEN** the log output SHALL be newline-delimited JSON with fields: `@t` (timestamp), `@l` (level), `@m` (message template), `@x` (exception), and named properties (request path, duration, etc.)

### Requirement: Enhanced health check endpoint
The system SHALL expose `GET /api/health` with detailed component status.

#### Scenario: Health endpoint returns component details
- **WHEN** a monitoring system calls `GET /api/health`
- **THEN** the response SHALL contain `status` (Healthy/Degraded/Unhealthy) and a `components` object with individual checks for: Neo4j connectivity, LLM endpoint reachability, and audit storage writability

#### Scenario: Neo4j failure degrades health
- **WHEN** Neo4j is unreachable
- **THEN** the health endpoint SHALL return `status: "Degraded"` and describe the Neo4j failure in the components

### Requirement: Prometheus metrics endpoint
The system SHALL expose `GET /metrics` for Prometheus scraping.

#### Scenario: Metrics endpoint returns Prometheus text
- **WHEN** Prometheus scrapes `GET /metrics`
- **THEN** the response SHALL contain metrics in Prometheus text format, including: HTTP request count, HTTP request duration, reasoning call count, and cache hit/miss count

### Requirement: OpenTelemetry tracing
The system SHALL export OpenTelemetry traces.

#### Scenario: Traces exported
- **WHEN** the application processes a request with OpenTelemetry configured
- **THEN** traces SHALL be exported to the configured OTLP endpoint (default: none, enabled via `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable)

#### Scenario: Trace spans captured
- **WHEN** a reasoning request is processed
- **THEN** the trace SHALL include spans for: full HTTP request, Neo4j query execution, and LLM API call
