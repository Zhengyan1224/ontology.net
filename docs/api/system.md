# System API

## Health

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/health` | Component-level health check |

**Response:**

```json
{
  "status": "Healthy",
  "components": {
    "neo4j": { "status": "Healthy", "description": "Connected" },
    "llm": { "status": "Healthy", "description": "Endpoint reachable" },
    "auditStorage": { "status": "Healthy", "description": "Writable" }
  },
  "timestamp": "2026-01-01T00:00:00Z"
}
```

## Feedback

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/feedback` | Submit execution feedback |

**POST /api/feedback:**

```json
{
  "execution_id": "decision-uuid",
  "status": "success",
  "result": {"Order/100": {"status": "completed"}}
}
```

## Audit

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/audit/{decisionId}` | Get audit record for a decision |

## Versions

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/versions` | List snapshots |
| POST | `/api/versions` | Create snapshot |
| POST | `/api/versions/{tag}/rollback` | Rollback to snapshot |

## Health Checks

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/health` | Detailed component health |

## Metrics

| Method | Path | Description |
|--------|------|-------------|
| GET | `/metrics` | Prometheus-formatted metrics |

## Notifications

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/notifications` | List notifications |
| POST | `/api/notifications/{id}/read` | Mark notification as read |

## Callbacks

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/callbacks` | List callback targets |
| POST | `/api/callbacks` | Register callback target |
| DELETE | `/api/callbacks/{id}` | Remove callback target |
