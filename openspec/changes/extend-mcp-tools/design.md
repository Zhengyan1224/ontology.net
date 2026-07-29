## Context

The existing MCP server (`MCP/McpServerService.cs`) registers 9 tools via `[McpServerTool]` attributes and exposes them over an SSE transport at `/mcp`. The platform already implements the underlying services that the new tools will surface:

- `ContextRetrievalService` — vector embedding generation + Neo4j vector index search + graph traversal expansion.
- `DriftDetectionWorker` — periodic background scan over registered datasources; results land in `NotificationService`.
- `VersionService` — snapshot store in Neo4j with create/list/rollback, but no diff between two arbitrary snapshots.
- `ReasoningService` — single-question reasoning with 3-dimensional confidence; no batch entry point.
- `AuditService` — append-only JSONL with retrieval by decision_id or time range; flat structure.
- `CallbackDispatcher` — HTTP push of actions plus a workflow for `/api/feedback`.

The MCP SDK model is request/response only; MCP 2025-06-18 introduces server-sent notifications (`notifications/*`) but tool invocation is still request/response. Tool-driven event streaming needs an explicit transport decision.

Stakeholders: AI agents integrating the platform as a tool source; operators using `/api/mcp` for ad-hoc queries; auditors reading the audit trail.

## Goals / Non-Goals

**Goals:**
- Add 6 new read-only/non-mutating MCP tools (5 read-only, `batch_reason` invokes the reasoning pipeline but does not mutate ontology state).
- Maximize reuse of existing services so the tools are thin MCP adapters.
- Make new tools discoverable through the existing tool enumeration (no client-side configuration).
- Introduce a small `DomainEventBus` so that subscription and decoupled publishing are possible without rewriting each service.
- Keep the public REST API surface unchanged.

**Non-Goals:**
- Implementing Resources or Prompts MCP surfaces (still Tool-only).
- Adding cross-instance language clients or non-C# SDKs.
- Replacing the existing audit JSONL store with a streaming log.
- Exposing write/mutation tools beyond what already exists.
- New datasource connectors (covered by separate proposals in the roadmap).
- Authentication/authorization for subscriptions (treated as a future concern).

## Decisions

### Decision 1: Each new tool wraps an existing service, not a parallel implementation
**Choice**: Tool methods are thin adapters that call into `ContextRetrievalService`, `VersionService`, `ReasoningService`, `AuditService`, `DriftDetectionWorker`, and a new `TraceService` / `VersionDiffService` / `BatchReasoningService` / `DomainEventBus`.

**Rationale**: Avoids behavior drift, keeps single source of truth, and makes the MCP layer trivially testable.
**Alternatives considered**: Re-implementing Cypher/embedding calls in the MCP layer — rejected as duplication.

### Decision 2: New helper services are added when no existing method fits
- `VersionDiffService` — computes ADD/MODIFY/DEPRECATE records between two `OntologyVersion` snapshots in Neo4j by deserializing each snapshot and diffing entity types, relationships, attributes, and rules.
- `BatchReasoningService` — wraps `ReasoningService.ReasonAsync` with a bounded `SemaphoreSlim` (default 5) and merges per-decision confidence into a unified rollup (worst-case + average across the 3 dimensions).
- `TraceService` — extracts the ordered chain from `AuditService` records + raw LLM output + linked rule/instance IDs; produces `TraceStep[]` with `step_index`, `kind` (retrieval/inference/rule_application/callback), `description`, and `evidence_refs`.
- `DomainEventBus` — in-process `Channel<DomainEvent>` with typed subscriptions; not persistent. `ReasoningService`, `ConsistencyChecker`, and `DriftDetectionWorker` publish events; subscriptions live up to 24 h and are cleaned on app shutdown.

**Rationale**: Keeps existing services single-responsibility and lets new capabilities evolve independently.
**Alternatives considered**: Extending `ReasoningService` to support batches inline — rejected as it bloats the hot path for single-question callers.

### Decision 3: `ontology.subscribe` returns event stream via Send Notification, not via tool-channel polling
**Choice**: The MCP SDK's `notifications/` message flow is used to push events to the connected client. The tool returns a `subscription_id`; events are then delivered as `notifications/message` payloads with `subscription_id` and `event` fields.

**Rationale**: Matches MCP 2025-06-18 server-to-client notification semantics. Avoids inventing a custom polling protocol.
**Alternatives considered**:
- HTTP webhook as part of subscription — deferred to a separate change (overlaps with `CallbackDispatcher`, which targets business systems, not agents). The `McpEvents` config block leaves room for a webhook URL to be added later.
- Long-poll tool — rejected for poor composability with agent frameworks.

**Caveat**: If the MCP SDK in use does not expose a programmatic `SendNotificationAsync` on the session, we will fall back to a polling-only contract: the tool returns a `subscription_id` and a `last_event_id`, and a companion `ontology.poll_events` tool is added. This fallback is documented in `Open Questions`.

### Decision 4: `ontology.batch_reason` uses bounded parallelism with backpressure, not unbounded fan-out
**Choice**: `SemaphoreSlim(maxConcurrent, maxConcurrent)` with `maxConcurrent` from `McpEvents.MaxBatchConcurrency` (default 5). Excess requests wait up to `BatchTimeoutSeconds` (default 60) then return a `throttled` per-item result.

**Rationale**: Protects the LLM provider rate limit and Neo4j connection pool from burst overload.
**Alternatives considered**: Queue with explicit job IDs (async batch) — rejected for v1; agents can call `ontology.reason` repeatedly if they need client-side queueing.

### Decision 5: `ontology.trace` derives causal order from LLM `reasoning_chain` text plus rule references, not from a stored graph
**Choice**: `TraceService` parses the structured `reasoning_chain` array already produced by `ReasoningService` (each item has `step`, `text`, `refs`), correlates with `InputData` and `RawLlmOutput` from audit, and attaches rule IDs from `validated_rules` metadata.

**Rationale**: Avoids adding a new persistent graph; reuses data we already store.
**Alternatives considered**: A dedicated `Trace` Neo4j subgraph (`(:Decision)-[:USED_RULE]->(:Rule)` etc.) — rejected for v1 as it duplicates audit content.

### Decision 6: `ontology.version_diff` computes deltas lazily on demand, not on each commit
**Choice**: Diffs are computed at call time by deserializing both snapshots and walking a deterministic key order. Results are not persisted.

**Rationale**: Storage stays small; correctness is trivially verified by callers. Diff is O(N) over entity count, typically <1 k entities per snapshot.
**Alternatives considered**: Pre-compute and store diffs at snapshot creation — rejected as it increases write latency on snapshots for a rarely-read artifact.

### Decision 7: `ontology.inspect_drift` returns the latest snapshot from `NotificationService`, not a live re-scan
**Choice**: Returns the most recent `DriftDetected` notification(s) with `last_check_at` and per-datasource summary. The agent can trigger a fresh scan through the existing REST `POST /api/drift/scan` endpoint if needed; the MCP tool stays read-only.

**Rationale**: MCP tools are surfaced to potentially low-privilege agents; read-only behavior keeps tool semantics uniform.
**Alternatives considered**: Add a `force_refresh` parameter — rejected to keep the tool read-only; an explicit REST call already exists for refresh.

### Decision 8: New models live in `Models/McpTools/` with stable JSON shapes
**Choice**: Tool response DTOs are named `ToolSearchResult`, `ToolDriftReport`, `ToolVersionDiff`, `ToolBatchReasonResult`, `ToolEventSubscription`, `ToolTraceStep` and live under `Models/McpTools/`. They use `System.Text.Json` `[JsonStringNumberConversion]`-friendly defaults and use snake_case via existing `JsonSerializerOptions`.

**Rationale**: Decouples tool contracts from internal service models; lets internal models evolve freely.
**Alternatives considered**: Reuse internal models directly — rejected because internal `DecisionResult` etc. carry fields that aren't useful to MCP clients.

## Risks / Trade-offs

- **MCP-sdk notification API may be unstable** → `ontology.subscribe` fallback to polling (`ontology.poll_events`) is documented; spec describes the contract, design pins the chosen path.
- **`DomainEventBus` not persistent** → If process restarts, in-flight events are lost. Trade-off accepted for v1 to avoid dependency on a real broker. Subscriptions also reset on restart.
- **`batch_reason` may starve single-question throughput** → Bounded `SemaphoreSlim` + per-item timeout protects hot path. Monitored via the existing health dashboard (next proposal adds metrics).
- **`trace` parsing of LLM output may be brittle** → `TraceService` is defensive: if `reasoning_chain` is missing, it falls back to a single-step trace using the audit record only.
- **Snapshot diff correctness under non-deterministic ordering** → `VersionDiffService` sorts keys before diffing. Trade-off: O(N log N) instead of O(N); acceptable for snapshot sizes.
- **`inspect_drift` returns stale data** → The `last_check_at` field is always returned so an agent can judge freshness; the agent is told to use REST for explicit refresh.
- **Tool count goes from 9 to 15** → Some agent frameworks cap tool lists; mitigated by clear titles and consistent naming (`ontology_*`). A future change may group tools via MCP capability prefixes.

## Migration Plan

1. Add new models and helper services in feature branches behind no flags (additive, no impact on existing 9 tools).
2. Register the 6 new `[McpServerTool]` methods on `McpServerService`. Existing clients ignoring unknown tools are unaffected.
3. Publish events into `DomainEventBus` from `ReasoningService`, `ConsistencyChecker`, `DriftDetectionWorker` — guarded so that a missing subscriber is a no-op.
4. Update `E2EIntegrationTests.cs` to assert tool count = 15 and add one smoke test per new tool (input shape, output JSON schema).
5. Rollback: Revert the change branch; the existing 9 tools continue to work because the bus publishing paths are guarded by null checks.

## Open Questions

1. **MCP SDK notification surface**: Does the installed `ModelContextProtocol` package expose `IServerSession.SendNotificationAsync`? If not, we ship the polling fallback (`ontology.poll_events`) in v1 and promote notifications in a follow-up once the SDK ships the API. To verify before implementation starts.
2. **Subscription TTL policy**: Default 24 h vs explicit unsubscribe-only. Leaning TTL-with-renewal for simplicity; final call during implementation.
3. **`batch_reason` partial-failure semantics**: Should a failed item block the batch response or be reported inline? Current design: inline `error` field per item, batch always returns HTTP 200 at MCP layer. Confirm during spec review.
4. **Should `ontology.trace` be able to trace a non-decision audit record (e.g., a drift scan)?** Initial scope: decision traces only. Other audit types remain out of scope for v1.
