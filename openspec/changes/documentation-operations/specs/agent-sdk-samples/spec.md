## ADDED Requirements

### Requirement: Python MCP client example
The project SHALL provide a Python example script demonstrating how to connect to the MCP server, discover tools, and invoke `ontology_reason`.

#### Scenario: Python client discovers and invokes tools
- **WHEN** the Python script is run with `SERVER_URL=http://localhost:5000`
- **THEN** it connects via SSE, lists all available tools, calls `ontology_reason` with a sample question, and prints the result

### Requirement: JavaScript MCP client example
The project SHALL provide a JavaScript (ESM) example demonstrating the same flow using the MCP SDK or plain fetch to SSE.

#### Scenario: JS client connects and invokes a tool
- **WHEN** the JS script is run with Node.js
- **THEN** it connects to the MCP SSE endpoint, discovers tools, invokes `ontology.get_entities`, and prints the entity list
