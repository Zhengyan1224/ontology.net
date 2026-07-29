## Context

The platform uses `ILogger<T>` injected via DI. All services log via the standard `_logger.LogInformation(...)`. Logs are plain text to `System.Console`. No correlation ID is propagated. The audit system (`AuditService`) uses its own JSONL file — that is not changing.

## Goals / Non-Goals

**Goals:**
- Serilog as the logging backend with JSON console output
- Every log event includes: `Timestamp`, `Level`, `MessageTemplate`, `CorrelationId`, `Component`, `EventType`
- Correlation ID propagated via `AsyncLocal` from HTTP request through the call chain
- Log level strategy documented and enforced via Serilog minimum level overrides per component
- Rolling file sink as optional configurable add-on

**Non-Goals:**
- Replacing AuditService JSONL — audit remains separate (appends `DecisionResult` records, not log lines)
- Logging of full instance data or PII (logged only at `Debug` level when explicitly enabled)
- Centralized log shipping (ELK/Loki configuration is environment-specific, documented in ops guide)

## Decisions

### Decision 1: Serilog over Microsoft.Extensions.Logging.Configuration
**Choice**: Install `Serilog.AspNetCore` which bridges into `ILogger<T>`. Configure in `Program.cs` with `builder.Host.UseSerilog()`. JSON formatter using `Serilog.Formatting.Compact.CompactJsonFormatter` for single-line JSON events.

**Rationale**: Standard .NET structured logging library; integrates perfectly with existing `ILogger<T>` injection points.
**Alternatives considered**: `Microsoft.Extensions.Logging` with `ConsoleJsonFormatter` — less flexible message template enrichment.

### Decision 2: Correlation ID via `AsyncLocal` middleware
**Choice**: A middleware reads `X-Correlation-Id` from the request header (or generates a new one), stores it in `AsyncLocal<string>`, and enriches every Serilog log event via `LogContext.PushProperty("CorrelationId", id)`. Services access via `ICorrelationContext` interface for manual logging.

**Rationale**: `AsyncLocal` flows through async/await automatically; no need to pass correlation ID as a method parameter through every service.
**Alternatives considered**: `HttpContext.Items` — not available outside request scope (background services). `DiagnosticSource` — too low-level.

### Decision 3: EventType classification per component
**Choice**: Each component logs with a fixed `EventType` string:
- `Reasoning.Request` / `Reasoning.Result` / `Reasoning.Error`
- `Cache.Hit` / `Cache.Miss` / `Cache.Write`
- `Drift.Check` / `Drift.Warning` / `Drift.Error`
- `Entity.Created` / `Entity.Updated` / `Entity.Deleted`
- `MCP.ToolInvocation`
- `Plugin.Loaded` / `Plugin.Error`

**Rationale**: Enables precise log filtering and alerting in central log systems.
**Alternatives considered**: Numeric event IDs — less readable in text output.

## Risks / Trade-offs

- **[Performance overhead of structured logging in hot paths]** → Serilog's `[LoggerMessage]` source generator (`LoggerMessage.Define`) avoids formatting overhead. Critical paths (reasoning pipeline) already use `LogInformation` — switched to `LoggerMessage` attribute for zero-allocation.
- **[Correlation ID leakage across requests]** → `AsyncLocal` is reset per request via middleware; background jobs generate their own correlation ID. Verified in testing.

## Migration Plan

1. Add Serilog packages, configure in `Program.cs`, verify JSON console output.
2. Add `CorrelationIdMiddleware` with `AsyncLocal` + `ICorrelationContext`.
3. Add `LoggerMessage` source-generated logging methods to hot paths (ReasoningService, DriftDetectionWorker, ConsistencyChecker).
4. Add `EventType` to all log calls.
5. Add `Serilog` section to `appsettings.json` with minimum level overrides.
6. Update `README.md` logging section.

## Open Questions

1. **Rolling file log retention**: Default 30 days; configurable via `Serilog.WriteTo.File.retainedFileCountLimit`.
2. **Minimum level for background workers**: Default `Information`; override to `Warning` for noisy workers.
