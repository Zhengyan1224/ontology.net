## 1. Foundation: Models, Config, Domain Event Bus

- [x] 1.1 Create `Models/McpTools/` folder and add base response DTOs: `ToolSearchResult`, `ToolDriftReport`, `ToolVersionDiff`, `ToolBatchReasonResult`, `ToolEventSubscription`, `ToolTraceStep`
- [x] 1.2 Add `McpEvents` configuration section to `Configuration.cs` with `SubscriptionTtlHours` (default 24), `MaxBatchConcurrency` (default 5), `BatchTimeoutSeconds` (default 60), `DeliveryLatencyTargetMs` (default 500)
- [x] 1.3 Bind `McpEvents` in `Program.cs` via `IOptions<McpEvents>`
- [x] 1.4 Create `Services/Events/DomainEvent.cs` model containing `event_id`, `event_type`, `payload`, `published_at`
- [x] 1.5 Create `Services/Events/DomainEventBus.cs` using `System.Threading.Channels.Channel<DomainEvent>` with per-subscription filtering and TTL tracking
- [x] 1.6 Add a typed event list constant (`EventTypes.DecisionCompleted`, `EventTypes.DriftDetected`, `EventTypes.SemanticConflictDetected`, `EventTypes.RuleConflictDetected`) for validation in `ontology.subscribe`
- [x] 1.7 Register `DomainEventBus` as a singleton hosted service in DI so it can be auto-started

## 2. Foundation: Helper Services

- [x] 2.1 Create `Services/Versioning/VersionDiffService.cs` with `ComputeDiffAsync(fromTag, toTag)` returning `ToolVersionDiff`; uses `VersionService.GetAllVersionsAsync` to load snapshots and walks entity/relationship/attribute/rule keys in sorted order
- [x] 2.2 Create `Services/Reasoning/BatchReasoningService.cs` with bounded `SemaphoreSlim(MaxBatchConcurrency)`; `RunBatchAsync(questions[], IOptions<McpEvents>)` returns per-item `results` and a unified `rollup` (worst + average across 3 dimensions)
- [x] 2.3 Create `Services/Trace/TraceService.cs` with `BuildTraceAsync(execution_id)` reading AuditService by execution_id; parses `reasoning_chain` array into ordered `TraceStep[]`; falls back to single-step inference trace when `reasoning_chain` missing
- [x] 2.4 Register `VersionDiffService`, `BatchReasoningService`, `TraceService` as singletons in DI
- [x] 2.5 Extend `ReasoningService.ReasonAsync` to publish `EventTypes.DecisionCompleted` after writing audit (guarded null-check on injected `DomainEventBus`)
- [x] 2.6 Extend `ConsistencyChecker.CheckSemanticContradictionsAsync` to publish `EventTypes.SemanticConflictDetected` (and `RuleConflictDetected` for rule-conflict branch) similarly guarded
- [x] 2.7 Extend `DriftDetectionWorker.RunDriftCheckAsync` to publish `EventTypes.DriftDetected` similarly guarded
- [x] 2.8 Expose `NotificationService.GetLatestDriftSnapshot()` returning the most recent `Notification` per datasource; used by `ontology.inspect_drift`

## 3. Tool: ontology.search

- [x] 3.1 Add `[McpServerTool(Name = "ontology_search", Title = "Semantic search", ReadOnly = true)]` method in `MCP/McpServerService.cs`
- [x] 3.2 Validate `query` non-empty (return `INVALID_ARGUMENT` otherwise); accept optional `limit` (default 10, max 50)
- [x] 3.3 Invoke `ContextRetrievalService` semantic search; map results to `ToolSearchResult[]` with `kind`, `name`, `description`, `score`, `matched_terms`
- [x] 3.4 Wrap `ContextRetrievalService` exceptions into structured `INTERNAL` errors naming the source service

## 4. Tool: ontology.inspect_drift

- [x] 4.1 Add `[McpServerTool(Name = "ontology_inspect_drift", Title = "Inspect drift", ReadOnly = true)]` method
- [x] 4.2 Call `NotificationService.GetLatestDriftSnapshot()`; map to `ToolDriftReport` with `datasources[]` (name, status, last_check_at, drift_items[]) and `summary` (total, drifted)
- [x] 4.3 Return `{ datasources: [], summary: { total: 0, drifted: 0 }, note: "no_scan_yet" }` when no scan has ever run
- [x] 4.4 Ensure the tool does NOT call `DriftDetectionWorker.RunDriftCheckAsync` (read-only contract)

## 5. Tool: ontology.version_diff

- [x] 5.1 Add `[McpServerTool(Name = "ontology_version_diff", Title = "Version diff", ReadOnly = true)]` method
- [x] 5.2 Resolve both `from` and `to` tags via `VersionService`; return `NOT_FOUND` listing the unresolved tag if either is missing
- [x] 5.3 Call `VersionDiffService.ComputeDiffAsync(from, to)` and map to `ToolVersionDiff` with deterministic ordering (object_type asc, object_name asc, kind asc)
- [x] 5.4 Return empty changeset with HTTP 200 when `from == to`

## 6. Tool: ontology.batch_reason

- [x] 6.1 Add `[McpServerTool(Name = "ontology_batch_reason", Title = "Batch reasoning")]` method
- [x] 6.2 Validate `questions` array is non-empty (return `INVALID_ARGUMENT` if empty)
- [x] 6.3 Call `BatchReasoningService.RunBatchAsync(questions)`; map each item result to either `DecisionResult` or `{ error: { code, message } }`
- [x] 6.4 Construct rollup with `worst_confidence`, `average_confidence`, `worst_dimension`, `count` (count excludes errored items)
- [x] 6.5 Ensure the tool returns at the MCP layer even on partial failures; never throws for a single item failure

## 7. Tool: ontology.subscribe (+ optional poll fallback)

- [x] 7.1 Add `[McpServerTool(Name = "ontology_subscribe", Title = "Subscribe to events")]` method
- [x] 7.2 Validate `event_types` array against the `EventTypes` constant; reject unknown entries with `INVALID_ARGUMENT` and a helper list
- [x] 7.3 Register subscription on `DomainEventBus`; return `{ subscription_id, event_types, expires_at }`
- [x] 7.4 Inspect MCP SDK for `IServerSession.SendNotificationAsync` / equivalent; if available, register a forwarder that emits `notifications/message` payloads matching each subscription filter
- [x] 7.5 If SDK does not support server-initiated notifications, also add `[McpServerTool(Name = "ontology_poll_events", Title = "Poll events", ReadOnly = true)]` returning events since `last_event_id` for the given `subscription_id`; return `NOT_FOUND` for unknown subscription_id
- [x] 7.6 Implement subscription TTL cleanup (24 h) in `DomainEventBus` via a background timer

## 8. Tool: ontology.trace

- [x] 8.1 Add `[McpServerTool(Name = "ontology_trace", Title = "Causal trace", ReadOnly = true)]` method
- [x] 8.2 Call `TraceService.BuildTraceAsync(execution_id)`; return `NOT_FOUND` for unknown execution_id
- [x] 8.3 Map output to `{ execution_id, steps: TraceStep[], source: "audit+reasoning" }`
- [x] 8.4 Verify no new audit JSONL line is written during the tool call (no `AuditService.Record*Async` invokes from the trace path)

## 9. DI Wiring & Configuration Integration

- [x] 9.1 Register all new helper services and `DomainEventBus` in `Program.cs`
- [x] 9.2 Add `McpEvents` config section to `appsettings.json` with default values
- [x] 9.3 Verify the existing `WithTools<McpServerService>()` registration picks up the 15 (or 16) tool methods automatically

## 10. Integration Tests

- [x] 10.1 Update existing tool-count test from 9 to 16 and add new tool-name assertions
- [x] 10.2 Add test asserting `NotificationService.GetLatestDriftSnapshot()` returns `{ note: "no_scan_yet", datasources: [], summary: { total: 0, drifted: 0 } }` for a fresh instance
- [x] 10.3 Add smoke test for `ontology_search` returning `INVALID_ARGUMENT` with empty query
- [x] 10.4 Add smoke test for `ontology_version_diff` with identical tags returning zero-count summary without hitting Neo4j
- [x] 10.5 Add smoke test for `ontology_batch_reason` with empty `questions` array returning `INVALID_ARGUMENT`
- [x] 10.6 Add smoke test for `ontology_subscribe` returning `subscription_id` and `event_types` echoed back + unknown event type validation
- [x] 10.7 Add smoke test for `ontology_trace` with unknown execution_id returning `NOT_FOUND`
- [x] 10.8 Add test for `DomainEventBus` subscribe + publish + poll round-trip
- [x] 10.9 Add TTL cleanup test for `DomainEventBus` removing expired subscriptions on next dispatch
- [x] 10.10 Run `dotnet build` and full test suite; 0 errors, 3 pre-existing warnings, all 22 tests pass

## 11. Verification & Polish

- [ ] 11.1 Manually invoke each new tool via the `/api/mcp` SSE handshake (curl script) and verify JSON schema matches the spec *(requires live Neo4j — deferred to integration testing)*
- [x] 11.2 Confirm existing 9 tools continue to pass their current tests (no regressions)
- [ ] 11.3 Update project README MCP section listing 16 supported tools *(deferred to documentation-operations change)*
