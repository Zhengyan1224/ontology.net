## ADDED Requirements

### Requirement: Streaming chat interface
The `ILlmService` SHALL expose a `ChatStreamingAsync` method returning `IAsyncEnumerable<string>` where each yielded string is a content delta from the LLM streaming response.

#### Scenario: Stream tokens from LLM
- **WHEN** `ChatStreamingAsync` is called with a system and user prompt
- **THEN** the returned `IAsyncEnumerable` yields token deltas as they arrive from the API, and the final enumerated string is identical to the non-streaming `ChatAsync` result

#### Scenario: Cancellation stops streaming
- **WHEN** the `CancellationToken` passed to `ChatStreamingAsync` is cancelled mid-stream
- **THEN** enumeration stops immediately and the HTTP connection is aborted

### Requirement: SSE reasoning endpoint
The system SHALL expose a `GET /api/reason/stream` SSE endpoint that streams the reasoning response token-by-token using `text/event-stream`.

#### Scenario: Stream full reasoning answer
- **WHEN** a client connects to `/api/reason/stream?question=...`
- **THEN** it receives SSE events with `data: {"type":"token","content":"..."}` for each LLM delta, followed by `data: {"type":"meta","confidence":...,"confidence_level":"..."}` and finally `data: {"type":"done"}`

#### Scenario: Question parameter required
- **WHEN** `question` parameter is missing or empty
- **THEN** the endpoint returns HTTP 400 with error `INVALID_ARGUMENT`
