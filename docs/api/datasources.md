# Datasources API

## Registration

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/datasources` | List registered datasources |
| GET | `/api/datasources/providers` | List supported providers |
| POST | `/api/datasources` | Register a new datasource |
| DELETE | `/api/datasources/{id}` | Remove a datasource |

**POST /api/datasources:**

```json
{
  "name": "Orders DB",
  "provider": "postgres",
  "connection_string": "Host=localhost;Database=orders",
  "scan_views": true,
  "scan_procedures": false,
  "custom_filters": {
    "include_table_regex": "^orders_",
    "exclude_table_regex": "^temp_"
  }
}
```

## Scanning

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/datasources/{id}/scan` | Full scan with entity suggestion |
| POST | `/api/datasources/{id}/scan-raw` | Raw scan (tables only) |
| POST | `/api/datasources/{id}/drift` | Detect drift since last scan |
| GET | `/api/datasources/{id}/test` | Test connection |

**Scan response:**

```json
{
  "dataSource": "Orders DB",
  "scannedTables": 12,
  "scannedViews": 3,
  "scannedProcedures": 0,
  "entities": [...],
  "relationships": [...]
}
```

## Plugins

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/datasources/plugins/reload` | Hot-reload scanner plugins |
