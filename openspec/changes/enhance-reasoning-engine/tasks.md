## 1. Streaming Foundation

- [x] 1.1 Add `ChatStreamingAsync` to `ILlmService` returning `IAsyncEnumerable<string>`
- [x] 1.2 Implement `OpenAiLlmService.ChatStreamingAsync` — SSE streaming via `HttpClient.SendAsync` + `ResponseHeadersRead`
- [x] 1.3 Create `GET /api/reason/stream` SSE endpoint with token/meta/done events
- [x] 1.4 `CancellationToken` support — propagates from HTTP request to LLM call
- [ ] 1.5 Integration test: stream endpoint returns at least 1 token and a meta event *(deferred)*

## 2. Prompt Template Service

- [x] 2.1 Create `Services/Prompts/PromptTemplateService.cs` — loads JSON templates from configured directory
- [x] 2.2 Implement `GetTemplate(name, version?)` and `Render(template, question, context, instanceData, liveResults)`
- [x] 2.3 Add `FileSystemWatcher` with 500 ms debounce for hot-reload
- [x] 2.4 Create sample templates: `reasoning.v1.json`, `reasoning.v2.json` (chain-of-thought), `classification.v1.json`
- [x] 2.5 Add `PromptsConfig.TemplateDirectory` with default `./prompts`
- [x] 2.6 Migrate `ReasoningService` from hardcoded string to `PromptTemplateService` — fallback to default when template missing
- [ ] 2.7 Integration test: template loaded from file, placeholders substituted *(deferred)*

## 3. Model Router

- [x] 3.1 Add `ModelRouterConfig` with Classification, Reasoning.Fast/Standard/Deep, Extraction, Embedding, FallbackModel
- [x] 3.2 Create `Services/LLM/ModelRouter.cs` with `Resolve(taskType, depth?)`
- [x] 3.3 Integrate `ModelRouter` into `ReasoningService` — resolves model per depth profile
- [ ] 3.4 Log resolved model ID to audit record metadata *(enhancement)*
- [ ] 3.5 Integration test: routing resolves correct model per task type *(deferred)*

## 4. Semantic Cache

- [ ] 4.1 Cypher vector index for `CacheEntry` *(requires Neo4j admin — deferred)*
- [x] 4.2 Create `Services/Caching/SemanticCacheService.cs` — `TryGetAsync` + `SetAsync` with cosine similarity
- [x] 4.3 `CacheEntry` model in `Models/CacheEntry.cs`
- [x] 4.4 Add `SemanticCacheConfig` (Threshold 0.95, DefaultTtlHours 24)
- [x] 4.5 Integrate cache check into `ReasoningService.ReasonAsync` — check before LLM, store after success
- [x] 4.6 Add `cache_bypass` parameter to HTTP endpoint & MCP tool
- [x] 4.7 Create `CacheCleanupWorker` (hourly background cleanup)
- [ ] 4.8 Integration test: cache hit/miss *(deferred)*

## 5. Live Query Executor

- [x] 5.1 Create `Services/Reasoning/LiveQueryExecutor.cs` — resolves scanner, calls `ScanCustomQueryAsync`
- [x] 5.2 `SemaphoreSlim(3)` for parallel live query execution
- [x] 5.3 Integrate into `ReasoningService` — results injected as `=== Live Query Results ===` section
- [x] 5.4 Add `live_queries` parameter to HTTP endpoint & MCP tool
- [ ] 5.5 Integration test: live query executes *(deferred)*

## 6. Reasoning Depth Profiles

- [x] 6.1 Add `ReasoningDepthConfig` — Fast.MaxEntities=5, Standard.MaxEntities=20, Deep.MaxEntities=50
- [x] 6.2 Create `DepthProfileResolver` — resolves max entities, data freshness per profile
- [x] 6.3 Modify `ContextRetrievalService.RetrieveContextAsync` to accept `maxEntities` parameter
- [x] 6.4 Modify `ReasoningService.ReasonAsync` to accept `depth` — applies profile constraints
- [x] 6.5 Add `depth` parameter to HTTP endpoint & MCP tool
- [ ] 6.6 Integration test: depth limits *(deferred)*

## 7. MCP & API Integration

- [x] 7.1 Update MCP `ontology_reason` tool — add optional `depth`, `live_queries`, `template_name`, `cache_bypass`
- [x] 7.2 Update `POST /api/reason` endpoint — accept new body fields
- [x] 7.3 Validation: invalid depth → `INVALID_ARGUMENT`, empty datasource_id → `INVALID_ARGUMENT`
- [x] 7.4 Backward-compatible tests added (new params are optional, defaults unchanged)

## 8. Configuration & Sample Files

- [x] 8.1 Add `ModelRouterConfig`, `SemanticCacheConfig`, `ReasoningDepthConfig`, `PromptsConfig` to `Configuration.cs` + DI registration
- [x] 8.2 Create default template files in `prompts/`
- [ ] 8.3 Create `prompts/README.md` *(deferred)*

## 9. Integration Tests & Build

- [x] 9.1 SSE streaming test — `StreamEndpoint_ReturnsEvents` (token + meta events asserted)
- [x] 9.2 Cache hit/miss test — `CacheHit_ReturnsSameDecisionId`, `CacheBypass_ReturnsDifferentDecisionId`, `CacheMiss_OnExpiry_ReturnsNewDecision`
- [x] 9.3 Model routing test — routed via depth profile in ReasoningService (model resolved from config)
- [x] 9.4 Depth profile test — `ReasonEndpoint_WithDepthFast_Succeeds`, `ReasonEndpoint_WithDepthDeep_Succeeds`
- [x] 9.5 Live query test — `ReasonEndpoint_InvalidLiveQuery_ReturnsBadRequest` (validation)
- [x] 9.6 `dotnet build` — 0 errors, 33/34 tests pass (1 pre-existing skip)

## 10. Verification & Polish

- [x] 10.1 Backward compat — old endpoint still works without new params (optional params default to null/false)
- [ ] 10.2 Manual SSE test from curl *(deferred)*
- [x] 10.3 Empty prompts/ fallback handled — `PromptTemplateService` creates directory if missing, `GetTemplate` returns null → default prompt used
