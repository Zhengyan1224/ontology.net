## Why

The platform currently uses `ILogger<T>` with default .NET console output. Log lines are plain text with no structured fields, making them difficult to search in centralized logging systems (ELK, Loki, Datadog). There is no log level strategy — all messages use `LogInformation` or `LogError` without semantic classification. Operators cannot filter logs by correlation_id, event_type, or component.

## What Changes

- **Serilog integration**: Replace default `ILogger` with Serilog, writing JSON-formatted logs to console and optionally to a rolling file.
- **Structured log schema**: Every log entry includes `@t` (timestamp), `@l` (level), `@mt` (message template), `CorrelationId`, `Component`, and `EventType`.
- **Log level strategy**: `Information` for normal operations; `Debug` for intra-request detail; `Warning` for recoverable issues; `Error` for failures; `Fatal` for startup failures.
- **Audit log remains JSONL** (not affected — AuditService is separate from ILogger).

## Capabilities

### New Capabilities
- `serilog-logging`: Structured JSON logging with Serilog, correlation ID propagation, and log level strategy

### Modified Capabilities
- *(none — logging is an infrastructure concern; no spec-level requirements change)*

## Impact

- **Code**: `Program.cs` — add `UseSerilog()`; remove/add logging statements across services to use structured templates (`LogInformation("Processing {QuestionId} with depth {Depth}", id, depth)` instead of `$"Processing {id}"`)
- **Dependencies**: `Serilog.AspNetCore`, `Serilog.Sinks.Console`, `Serilog.Sinks.File`
- **Configuration**: `appsettings.json` gains `Serilog` section (minimum levels, sink config)
- **No BREAKING changes**: existing `ILogger<T>` usage continues to compile
