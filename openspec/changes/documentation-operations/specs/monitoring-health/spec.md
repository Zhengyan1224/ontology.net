## ADDED Requirements

### Requirement: Extended health endpoint
`GET /api/health` SHALL return platform status, version, uptime, and dependency status.

#### Scenario: Health returns all dependencies
- **WHEN** `GET /api/health` is called
- **THEN** it returns `{ status: "healthy", version, uptime: "HH:MM:SS", dependencies: { neo4j: "connected"|"error", llm: "reachable"|"unreachable", audit: "writable"|"error" } }`

#### Scenario: Neo4j failure reflected
- **WHEN** Neo4j is unreachable
- **THEN** `status` is `"degraded"`, `dependencies.neo4j` is `"error"`

### Requirement: Prometheus metrics endpoint
The system SHALL expose `GET /api/metrics` returning Prometheus-format text metrics.

#### Scenario: Metrics include request counters
- **WHEN** `GET /api/metrics` is scraped
- **THEN** it includes counters for total HTTP requests, reasoning calls, cached responses, drift checks, and active error counts

#### Scenario: Metrics are cumulative
- **WHEN** the same metric is scraped twice
- **THEN** counter values monotonically increase (or reset to zero on process restart)
