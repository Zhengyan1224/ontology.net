## Why

The current `ReasoningService` is synchronous, single-model, single-prompt, and stateless. Each call independently queries the LLM with a static prompt template and no reuse of prior results. As the platform scales to higher query volumes and more diverse reasoning tasks, this flat architecture drives unnecessary latency (no streaming), cost (no caching), and rigidity (no model routing or prompt versioning). Users need real-time progress feedback, cheaper handling of simple queries, and the ability to inject live data mid-reasoning.

## What Changes

- **Streaming reasoning**: new `/api/reason/stream` SSE endpoint and MCP-compatible streaming contract; `ILlmService` gains `ChatStreamingAsync` returning `IAsyncEnumerable<string>`.
- **Prompt template management**: versioned, named prompt templates stored in `prompts/` directory (JSON); `ReasoningService` resolves by template name + version; system prompt is no longer hardcoded.
- **Multi-model routing**: `ModelRouter` that maps task type (classification, extraction, reasoning, embedding) to model configurations from config; `ReasoningService` delegates to router instead of using a single model.
- **Semantic caching**: `SemanticCacheService` backed by Neo4j (store question embedding + response hash); on cache hit, returns previous result; configurable TTL per entry.
- **Real-time data injection**: `ReasoningService` accepts optional `live_queries` (list of `{ source_datasource, sql_query }`) executed at inference time, results injected into prompt context.
- **Reasoning depth control**: `ReasoningService` accepts `depth` parameter (`fast`/`standard`/`deep`); controls prompt detail level, LLM model selection (via router), and context retrieval breadth.

## Capabilities

### New Capabilities
- `streaming-reasoning`: SSE streaming endpoint for real-time reasoning output
- `prompt-templates`: Versioned, file-based prompt template management with hot-reload
- `model-routing`: Task-type-based model selection with fallback and cost tracking
- `semantic-cache`: Embedding-based response caching for semantically similar questions
- `live-data-injection`: Execute SQL queries during reasoning and inject results into context
- `reasoning-depth`: Configurable depth profiles (`fast`/`standard`/`deep`) controlling prompt, model, and context scope

### Modified Capabilities
- `context-reasoning`: `ReasoningService` upgraded to support streaming, model routing, depth control, and live data; system prompt no longer hardcoded
- `mcp-server`: `ontology_reason` tool supports new `depth`, `live_queries`, and `template_name` parameters (backward compatible)

## Impact

- **Code**:
  - `ILlmService` — add `ChatStreamingAsync` returning `IAsyncEnumerable<string>`
  - `ReasoningService.cs` — major refactor: extract hardcoded prompt into template resolver; add streaming code path; integrate `ModelRouter`, `SemanticCacheService`, `LiveQueryExecutor`, depth profiles
  - New services: `PromptTemplateService`, `ModelRouter`, `SemanticCacheService`, `LiveQueryExecutor`, `ReasoningDepthProfiles`
  - `Program.cs` — new `/api/reason/stream` SSE endpoint; register new services
  - `MCP/McpServerService.cs` — extend `ontology_reason` with optional parameters; add `ontology_reason_stream` tool if MCP supports streaming
- **APIs**: New REST `GET /api/reason/stream?question=...&depth=fast` SSE endpoint; existing `POST /api/reason` gains optional `depth`, `live_queries`, `template_name` body fields
- **Dependencies**: None new (`IAsyncEnumerable` is BCL)
- **Configuration**: New `ModelRouterConfig`, `SemanticCacheConfig`, `ReasoningDepthConfig` sections
