## ADDED Requirements

### Requirement: Serilog structured logging
The system SHALL use Serilog as its logging backend with JSON-formatted console output.

#### Scenario: JSON log output
- **WHEN** the application runs
- **THEN** each log line is a single-line JSON object with at least `@t` (timestamp), `@l` (level), `@mt` (message template), and `@fields` containing `CorrelationId`, `Component`, `EventType`

#### Scenario: Log level configuration
- **WHEN** `appsettings.json` sets `Serilog.MinimumLevel.Default` to `"Warning"`
- **THEN** only Warning and above log events are written

#### Scenario: Component-level override
- **WHEN** `appsettings.json` sets `Serilog.MinimumLevel.Override["OntologyPlatform.Services.Reasoning"]` to `"Debug"`
- **THEN** the ReasoningService logs at Debug level while other components respect the Default minimum

### Requirement: Correlation ID propagation
Every HTTP request SHALL receive a correlation ID (from `X-Correlation-Id` header or newly generated) that flows through the entire call chain and is included in every log event.

#### Scenario: Request with correlation header
- **WHEN** a client sends `X-Correlation-Id: "req-abc-123"`
- **THEN** all log events during that request include `"CorrelationId": "req-abc-123"`

#### Scenario: Request without correlation header
- **WHEN** a client sends no correlation header
- **THEN** a new UUID is generated and included in all log events

#### Scenario: Background service correlation
- **WHEN** a background service (e.g., DriftDetectionWorker) runs
- **THEN** it generates its own correlation ID per run cycle, logged as `"CorrelationId": "drift-<uuid>"`

### Requirement: EventType classification
Every log event SHALL include an `EventType` field for semantic filtering.

#### Scenario: Logging an event
- **WHEN** a reasoning request is logged
- **THEN** the log event includes `"EventType": "Reasoning.Request"`

#### Scenario: Filtering by EventType
- **WHEN** an operator searches logs for `EventType: "Cache.Hit"`
- **THEN** all cache hit events are returned

### Requirement: File sink (optional)
The system SHALL support an optional rolling file log sink configured via `appsettings.json`.

#### Scenario: File sink enabled
- **WHEN** `Serilog.WriteTo[].Name` is `"File"`
- **THEN** logs are written to the configured path with 30-day retention
