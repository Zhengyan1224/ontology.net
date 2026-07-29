## 1. Serilog Setup

- [ ] 1.1 Add `Serilog.AspNetCore`, `Serilog.Sinks.Console`, `Serilog.Sinks.File` NuGet packages
- [ ] 1.2 Configure Serilog in `Program.cs`: `builder.Host.UseSerilog()`, `CompactJsonFormatter`, console sink
- [ ] 1.3 Add `Serilog` section to `appsettings.json` with minimum levels and file sink (optional)
- [ ] 1.4 Verify JSON-formatted log output on startup: `{"@t":"...","@l":"INFO","@mt":"Now listening on..."}`

## 2. Correlation ID Middleware

- [ ] 2.1 Create `Services/Logging/CorrelationContext.cs` implementing `ICorrelationContext` with `AsyncLocal<string>`
- [ ] 2.2 Create `CorrelationIdMiddleware` — read `X-Correlation-Id` header or generate UUID, push to `LogContext.PushProperty("CorrelationId", id)` and set on `ICorrelationContext`
- [ ] 2.3 Register middleware in `Program.cs` pipeline before `UseRouting`
- [ ] 2.4 Add correlation ID to background workers: `DriftDetectionWorker` sets `CorrelationId = $"drift-{Guid.NewGuid()}"` per cycle; `ConsistencyChecker` per async check
- [ ] 2.5 Verify correlation ID appears in every log event on test request

## 3. EventType Classification

- [ ] 3.1 Define `EventTypes` constants class in `Models/Logging.cs` — `Reasoning.Request`, `Reasoning.Result`, `Reasoning.Error`, `Cache.Hit`, `Cache.Miss`, `Cache.Write`, `Drift.Check`, `Drift.Warning`, `Drift.Error`, `Entity.Created`, `Entity.Updated`, `Entity.Deleted`, `MCP.ToolInvocation`, `Plugin.Loaded`, `Plugin.Error`
- [ ] 3.2 Add `EventType` as a `LogContext.PushProperty` in each component's log calls
- [ ] 3.3 Update all existing `_logger.Log*` calls across services to use structured templates with `EventType`, `CorrelationId`, and component name properties

## 4. LoggerMessage Source Generators (Hot Paths)

- [ ] 4.1 Create `Services/Logging/LoggerMessages.cs` with `[LoggerMessage]` source-generated methods for hot paths: `ReasoningRequestStarted`, `ReasoningRequestCompleted`, `CacheHit`, `CacheMiss`, `DriftDetected`, `EntityCreated`
- [ ] 4.2 Replace `_logger.LogInformation("...")` in `ReasoningService.ReasonAsync` with source-generated equivalents
- [ ] 4.3 Replace hot-path logging in `DriftDetectionWorker`, `ConsistencyChecker`, `SemanticCacheService`

## 5. Verification

- [ ] 5.1 `dotnet build` — 0 errors, 0 warnings
- [ ] 5.2 Run E2E integration tests, verify JSON logs contain all required fields
- [ ] 5.3 Search logs by `EventType` = "Reasoning.Request" and confirm at least one match per reasoning call
- [ ] 5.4 Verify correlation ID unique per request and identical within a single request's logs
- [ ] 5.5 Test file sink: enable in config, verify rolling file appears in configured path
