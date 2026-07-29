## Why

The MCP server currently exposes 9 read/write tools focused on ontology queries, reasoning, and audit retrieval. As agents integrate the platform into larger workflows, they hit recurring gaps: no semantic cross-entity search, no way to inspect concept drift status, no version comparison, no batch reasoning, no event subscription for async completion, and no causal trace for explainability beyond the flat audit log. These gaps force agents into multiple round-trips and lossy re-reasoning, limiting composability.

## What Changes

- **Add `ontology.search` tool**: natural-language semantic search over entity types and relationships using the existing vector index + graph traversal (reuses `ContextRetrievalService`).
- **Add `ontology.inspect_drift` tool**: returns current drift status per datasource plus last check timestamp and unmatched/recently-changed schema objects (reuses `DriftDetectionWorker.RunDriftCheckAsync` and notification store).
- **Add `ontology.version_diff` tool**: returns change records between two version tags (ADD/MODIFY/DEPRECATE) and a high-level summary. Reuses `VersionService` snapshot store; project diff logic to be added.
- **Add `ontology.batch_reason` tool**: accepts an array of questions (optionally grouped by entity scope) and returns parallel `DecisionResult` outputs with a unified confidence report. Reuses `ReasoningService`.
- **Add `ontology.subscribe` tool**: registers an SSE/Webhook subscription for platform events (decision completed, drift detected, semantic conflict detected, rule conflict detected). Delivers events via existing MCP transport or HTTP callback. Adds an in-process event bus (`DomainEventBus`) that other services publish to.
- **Add `ontology.trace` tool**: returns the causal chain for a decision by joining audit record + LLM raw output + rule support evidence, structured as ordered reasoning steps with links back to ontology elements. Adds a `TraceService` that orchestrates `AuditService` + `ReasoningService` artifacts.

## Capabilities

### New Capabilities
- `mcp-search`: Semantic search tool exposing the ContextRetrievalService through MCP with ordered ranked results.
- `mcp-drift-inspection`: Read-only drift status tool exposing DriftDetectionWorker results through MCP.
- `mcp-version-diff`: Version comparison tool computing delta between two snapshots.
- `mcp-batch-reason`: Batch reasoning tool with parallel execution and unified confidence rollup.
- `mcp-event-subscription`: Event subscription tool backed by an in-process domain event bus with SSE/Webhook delivery.
- `mcp-causal-trace`: Causal trace tool assembling step-by-step explainability from audit + reasoning artifacts.

### Modified Capabilities
- `mcp-server`: Adds 6 new tool registrations to the existing MCP server (non-breaking addition). The existing 9 tools are unchanged. The capability now requires the MCP server to support event streaming for subscriptions (transport-level extension).

## Impact

- **Code**:
  - `MCP/McpServerService.cs` — add 6 new `[McpServerTool]` methods; may require server-level SSE notification support (per MCP spec 2025-06-18) for `ontology.subscribe`.
  - New services: `TraceService`, `DomainEventBus`, `VersionDiffService`, `BatchReasoningService` (or extension methods on existing services).
  - Modified services: `DriftDetectionWorker` (expose last check snapshot), `NotificationService` (publish events to bus), `ReasoningService` (publish "decision completed" event, expose batch method), `ConsistencyChecker` (publish "conflict detected" event).
  - New models: `ToolSearchResult`, `ToolDriftReport`, `ToolVersionDiff`, `ToolBatchReasonResult`, `ToolEventSubscription`, `ToolTraceStep`, `DomainEvent`.
- **APIs**: No public REST changes (tools are MCP-only). Existing REST endpoints unchanged.
- **Dependencies**: MCP SDK already in use. No new package changes required unless SSE subscription requires `System.Threading.Channels` (already in BCL).
- **Configuration**: New optional section `McpEvents` for subscription retention (default 24 h) and max concurrent batch-reason requests (default 5).
- **Tests**: Extend `E2EIntegrationTests.cs` to enumerate expected tools = 15 (9 existing + 6 new) per /api/mcp and at least one tool-discovery smoke test per new tool.
