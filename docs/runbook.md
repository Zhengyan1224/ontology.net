# Operations Runbook

## Startup

```bash
# Development
docker compose up -d neo4j
dotnet run --project src/OntologyPlatform

# Production
docker compose up -d
```

## Health Check

```
GET /api/health
```

Expected: `{"status":"Healthy","components":{...}}`

If status is `Degraded` or `Unhealthy`, check individual component status.

## Logs

Logs are written to stdout as newline-delimited JSON. Each event has fields:
- `@t` — timestamp (ISO 8601)
- `@l` — level (Information, Warning, Error)
- `@m` — message template
- `@x` — exception (if any)

To view in human-readable format:
```bash
docker logs ontology-api -f | ConvertFrom-Json | Format-List
```

## Common Issues

| Symptom | Likely Cause | Fix |
|---------|-------------|-----|
| Neo4j connection refused | Neo4j not started | `docker compose up -d neo4j` |
| LLM calls fail | Missing or invalid API key | Check `Llm__ApiKey` env var |
| Scan fails | Bad connection string | Verify credentials via `/api/datasources/{id}/test` |
| 500 on any request | Check application logs | `docker logs ontology-api` |

## Restart

```bash
docker compose restart api
```

## Backup

Neo4j backups: use Neo4j's `neo4j-admin database dump` or `docker compose exec neo4j neo4j-admin database dump neo4j --to-path=/backups`
