# MCP (Model Context Protocol) API

## SSE Endpoint

```
GET /mcp/   →   text/event-stream
POST /mcp/message?sessionId={id}
```

Connect to `GET /mcp/` to receive an `endpoint` event with the session-specific message URL, then POST JSON-RPC messages to it.

## Available Tools (16)

| Tool | Description |
|------|-------------|
| `ontology_get_entities` | List all entity types |
| `ontology_get_entity` | Get entity type by name |
| `ontology_get_relationships` | List all relationships |
| `ontology_get_rules` | Get rules (optional entity type filter) |
| `ontology_get_instances` | List instances of a type |
| `ontology_get_instance` | Get single instance by type + id |
| `ontology_reason` | LLM reasoning with ontology context |
| `ontology_validate` | Validate an action against rules |
| `ontology_explain` | Explain what an entity type means |
| `ontology_search` | Semantic search across the ontology |
| `ontology_inspect_drift` | Check for schema drift on all datasources |
| `ontology_version_diff` | Diff two ontology snapshots |
| `ontology_batch_reason` | Run multiple reasoning queries in parallel |
| `ontology_subscribe` | Subscribe to domain events |
| `ontology_poll_events` | Poll for new events on a subscription |
| `ontology_trace` | Trace causal chain for a decision |

All tools accept parameters as named arguments in the JSON-RPC `params` object.
