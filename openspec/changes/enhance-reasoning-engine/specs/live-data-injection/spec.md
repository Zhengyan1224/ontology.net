## ADDED Requirements

### Requirement: Live query injection
The reasoning pipeline SHALL support executing named SQL queries against registered datasources during inference and injecting the results into the prompt context.

#### Scenario: Live query executed and injected
- **WHEN** a reasoning request includes `live_queries: [{ datasource_id: "ds-1", query_name: "recent_orders" }]`
- **THEN** `LiveQueryExecutor` resolves datasource "ds-1", executes the named custom query, and the results appear in the prompt under `{live_query_results}`

#### Scenario: Unknown datasource returns error
- **WHEN** `live_queries` references a datasource_id that is not registered
- **THEN** the endpoint returns HTTP 400 with code `INVALID_DATASOURCE`

#### Scenario: Unknown query name returns warning
- **WHEN** `live_queries` references a query_name not defined in the datasource's `CustomQueries`
- **THEN** a warning is logged and the reasoning proceeds without that query's data

#### Scenario: Bounded parallelism
- **WHEN** multiple live queries are specified
- **THEN** they are executed in parallel with a `SemaphoreSlim(3)` concurrency limit

### Requirement: Live query security
The `LiveQueryExecutor` SHALL only execute named queries from `DataSourceConfig.CustomQueries` and SHALL NOT accept raw SQL in the request body.

#### Scenario: Raw SQL rejected
- **WHEN** a request body contains `{ sql: "SELECT * FROM secrets" }` instead of a query name
- **THEN** the field is silently ignored
