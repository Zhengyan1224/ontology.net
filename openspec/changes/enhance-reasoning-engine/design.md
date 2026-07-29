## Context

The reasoning pipeline (`ReasoningService`) currently follows a strict 4-step flow:

1. `ContextRetrievalService.RetrieveContextAsync(question)` — vector search + graph traversal
2. Build system prompt + user prompt from hardcoded strings
3. `ILlmService.ChatAsync(systemPrompt, userPrompt)` — single synchronous LLM call
4. Parse JSON response, wrap in `DecisionResult`

There is no streaming, no caching, no model selection, no live data, and no prompt versioning. The `ILlmService` interface is minimal: `ChatAsync`, `ChatStructuredAsync<T>`, `GetEmbeddingAsync`. The `LlmConfig` supports a single model + embedding model.

Stakeholders: AI agents calling `/api/reason` or MCP `ontology_reason`; human operators using the health panel; developers integrating the platform into time-sensitive business workflows.

## Goals / Non-Goals

**Goals:**
- SSE streaming endpoint returning tokens as they arrive from the LLM
- File-based prompt template system with versioning and hot-reload
- Model router that selects LLM based on task type (`classification`, `reasoning`, `extraction`, `embedding`)
- Semantic cache using Neo4j embeddings + approximate nearest neighbor search
- Live SQL query execution from datasource connections mid-reasoning
- Three depth profiles (`fast`, `standard`, `deep`) with tunable parameters
- Backward-compatible API: existing `/api/reason` callers continue working unchanged

**Non-Goals:**
- Multi-turn conversational state (each reasoning call is independent)
- Persistent prompt template editing UI (file-based is sufficient for v1)
- Cross-agent cache invalidation (TTL-based only for v1)
- Full SQL query IDE in the reasoning UI (simple pre-defined query list)
- LLM result quality benchmarking dashboard

## Decisions

### Decision 1: `ILlmService.ChatStreamingAsync` returns `IAsyncEnumerable<string>`
**Choice**: New method on `ILlmService`:
```csharp
IAsyncEnumerable<string> ChatStreamingAsync(string systemPrompt, string userMessage, string? model = null);
```
`OpenAiLlmService` implements it using `HttpClient.GetStreamAsync` + `StreamReader` reading SSE lines (`data: {...}` chunks), yielding each content delta.

**Rationale**: Standard .NET streaming pattern; caller controls enumeration and can cancel via `CancellationToken`.
**Alternatives considered**: `Channel<string>` — adds indirection; callback-based `Action<string>` — less composable.

### Decision 2: Prompt templates are JSON files in `prompts/` with hot-reload via `FileSystemWatcher`
**Choice**: Each template file is named `<name>.v<version>.json` (e.g., `reasoning.v1.json`). Contents:
```json
{ "system": "You are...", "user": "Question: {question}\nContext: {context}", "version": 1 }
```
`PromptTemplateService` reads all files at startup, watches for changes, and provides `GetTemplate(name, version?)`.

**Rationale**: Zero-dependency, operator-editable without recompilation, Git-trackable.
**Alternatives considered**: Neo4j-stored templates — slower iteration; environment variables — no versioning.

### Decision 3: Model router uses a task-type → model-id mapping from config
**Choice**: `ModelRouterConfig` has entries like:
```json
{ "classification": "gpt-4o-mini", "reasoning": { "fast": "gpt-4o-mini", "standard": "gpt-4o", "deep": "o1-preview" }, "embedding": "text-embedding-3-small" }
```
`ModelRouter.Resolve(taskType, depth?)` returns model ID; `FallbackModel` used when task type is not mapped.

**Rationale**: Configuration-driven; no code changes needed to add models or change routing.
**Alternatives considered**: LLM-based model selection — recursive bootstrap problem.

### Decision 4: Semantic cache stores query+response in Neo4j with vector index
**Choice**: `SemanticCacheService`:
- On write: embed question → store `(:CacheEntry {question_hash, response_json, embedding, created_at, ttl_hours})` with a vector index on embedding
- On read: embed question → vector search for top-1 with cosine similarity > threshold (default 0.95) → if hit and not expired, return cached response

**Rationale**: Reuses existing Neo4j + existing embedding pipeline; no extra infrastructure.
**Alternatives considered**: Redis with RediSearch — adds dependency; in-memory `ConcurrentDictionary` — no persistence across restarts.

### Decision 5: Live queries are pre-defined named queries in the request body
**Choice**: The `/api/reason` request body gains an optional `live_queries` array:
```json
{ "question": "...", "live_queries": [ { "datasource_id": "ds-1", "query_name": "recent_orders" } ] }
```
`LiveQueryExecutor` resolves the datasource, gets its scanner, and calls `ScanCustomQueryAsync(query_name, sql)` to retrieve live data, then injects into the prompt context.

**Rationale**: Predefined named queries prevent arbitrary SQL injection from untrusted callers.
**Alternatives considered**: Full SQL in request body — security risk.

### Decision 6: Depth profiles control prompt, model, and context breadth
**Choice**: Three depth profiles configured in `ReasoningDepthConfig`:

| Profile | Model (via router) | Context entities (max) | Prompt detail level |
|---------|-------------------|----------------------|-------------------|
| `fast`  | classification     | 5                    | Short: focus on rules only |
| `standard` | reasoning/standard | 20                 | Full context with relationships |
| `deep`  | reasoning/deep     | 50 + graph expansion | Full context + instance data + live queries + step-by-step chain-of-thought |

**Rationale**: Simple enum-based control; each dimension (model, context, prompt) is independently configurable.
**Alternatives considered**: Single "temperature + model" slider — less granular.

## Risks / Trade-offs

- **[Streaming adds complexity to MCP integration]** → MCP 2025-06-18 has no streaming tool contract; the streaming reasoning is exposed as REST SSE only. MCP callers use the existing synchronous tool.
- **[Semantic cache may return stale results]** → TTL and `data_freshness` confidence dimension mitigate. Callers can opt out per-request with `cache_bypass: true`.
- **[Live queries increase reasoning latency]** → Queries run in parallel bounded by `SemaphoreSlim(3)`. Documented in reasoning depth guide.
- **[Prompt template hot-reload may produce partial reads]** → `PromptTemplateService` writes to temp file then renames; watcher debounces at 500 ms.
- **[Model router cost surprises]** → Each resolved model logs its task-type and call cost (approximate token count) to the audit record for observability.

## Migration Plan

1. Add `ChatStreamingAsync` to `ILlmService` + implement in `OpenAiLlmService` — no callers yet, existing behavior unchanged.
2. Create `PromptTemplateService` with file watcher, ship sample prompt files, migrate `ReasoningService` system prompt to template.
3. Create `ModelRouter`, integrate into `ReasoningService` — existing single-model config acts as fallback.
4. Create `SemanticCacheService` with Neo4j vector index — add cache read/write to reasoning pipeline.
5. Create `LiveQueryExecutor` + `DepthProfiles` config.
6. Refactor `ReasoningService.ReasonAsync` to consume all new services; add streaming code path.
7. Add `/api/reason/stream` SSE endpoint.
8. Extend MCP `ontology_reason` with optional `depth`, `live_queries`, `template_name` parameters.
9. Integration tests: streaming, cache hit/miss, model routing, live query, depth profiles.
10. Rollback: revert change branch; `ILlmService` interface addition is non-breaking (default implementation not needed since existing callers don't use streaming).

## Open Questions

1. **MCP streaming tools**: Does any MCP SDK version 2025-06-18 support streaming tool results? If yes, map `ontology_reason_stream` as a tool; if not, SSE-only is acceptable.
2. **Cache similarity threshold**: Tune default 0.95 during implementation — too high misses many, too low returns wrong results.
3. **Prompt template placeholder format**: `{question}` vs `{{question}}` vs `$question`. Design picks `{name}` with `{{` escape for literal braces, matching `string.Format` convention.
4. **Depth profile storage**: `appsettings.json` vs a separate `depth-profiles.json` file. Design picks `appsettings.json` within the new `ReasoningDepthConfig` section for simplicity.
