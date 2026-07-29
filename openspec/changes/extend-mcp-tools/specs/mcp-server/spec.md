## MODIFIED Requirements

### Requirement: MCP protocol compliance
The system SHALL expose an MCP (Model Context Protocol) server that AI agents can connect to. The server SHALL support pure Tool mode (no Resources), as required by agent platforms that only support Tool invocation. The server SHALL register a total of 15 tools: the initial 9 tools plus 6 extension tools introduced by the `extend-mcp-tools` change (`ontology.search`, `ontology.inspect_drift`, `ontology.version_diff`, `ontology.batch_reason`, `ontology.subscribe`, `ontology.trace`, and optionally `ontology.poll_events` as a fallback).

#### Scenario: MCP server starts
- **WHEN** the platform starts
- **THEN** an MCP-compatible server endpoint is available for agent connections and tool enumeration returns 15 (or 16 if the polling fallback is enabled) tools

#### Scenario: MCP server supports server-initiated notifications
- **WHEN** an agent has subscribed via ontology.subscribe and a domain event is published
- **THEN** the MCP server delivers a `notifications/message` payload to that agent within `McpEvents.DeliveryLatencyTargetMs` (default 500 ms)
