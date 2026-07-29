## ADDED Requirements

### Requirement: Streaming reasoning chat interface
The reason page SHALL display a chat-style interface where the user enters a question and sees the LLM response streamed token-by-token in real time.

#### Scenario: Submit question and stream response
- **WHEN** user types a question and clicks "推理" (Reason)
- **THEN** the UI connects to `GET /api/reason/stream?question=...` via `EventSource`, and tokens are appended to a message bubble with a typewriter animation (20 ms per token)

#### Scenario: Confidence meter display
- **WHEN** the `meta` SSE event is received containing `confidence` and `confidence_level`
- **THEN** the UI renders a confidence gauge (color-coded bar: green for high, yellow for medium, red for low) below the response

#### Scenario: Action buttons rendered from decision
- **WHEN** the `meta` event includes an `actions` array
- **THEN** each action is rendered as a clickable button showing the action name and target entity

#### Scenario: Loading and error states
- **WHEN** the question is being processed
- **THEN** a spinner or "思考中..." indicator is shown
- **WHEN** the SSE connection fails or returns an error
- **THEN** the error message is displayed in the chat bubble in red

#### Scenario: Streaming reason with depth selector
- **WHEN** a depth selector (`fast`/`standard`/`deep`) is provided in the UI
- **THEN** the selected depth is passed as a query parameter to `/api/reason/stream`
