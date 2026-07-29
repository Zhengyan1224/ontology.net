# Reasoning API

## POST /api/reason

Run a reasoning query against the ontology.

**Request Body:**

```json
{
  "question": "What is the status of order 100?",
  "entity_ids": ["Order/100"],
  "depth": "standard",
  "live_queries": [{"datasource_id": "ds1", "query_name": "order_status"}],
  "template_name": "reasoning",
  "cache_bypass": false
}
```

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `question` | string | yes | Business question |
| `entity_ids` | string[] | no | Entity IDs to load as context |
| `depth` | string | no | `fast`, `standard` (default), or `deep` |
| `live_queries` | object[] | no | Datasource queries to run inline |
| `template_name` | string | no | Prompt template name |
| `cache_bypass` | bool | no | Skip semantic cache |

**Response:**

```json
{
  "decision_id": "uuid",
  "conclusion": "The order is...",
  "reasoning_chain": ["Step 1...", "Step 2..."],
  "confidence": 0.95,
  "confidence_level": "high",
  "actions": [{"action": "notify", "target_entity": "Order/100"}],
  "timestamp": "2026-01-01T00:00:00Z"
}
```

## GET /api/reason/stream

SSE-streamed reasoning. Same parameters as query string.

```text
GET /api/reason/stream?question=What+is...&depth=fast

data: {"type":"token","content":"The "}
data: {"type":"token","content":"order "}
data: {"type":"meta","decision_id":"...","confidence":0.9}
data: {"type":"done","conclusion":"The order is...","reasoning_chain":[...]}
```
