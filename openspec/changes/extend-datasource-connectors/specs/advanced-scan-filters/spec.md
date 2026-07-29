## ADDED Requirements

### Requirement: Extended DataSourceConfig fields
The `DataSourceConfig` class SHALL gain the following optional fields:
- `ScanViews` (bool, default false)
- `ScanProcedures` (bool, default false)
- `CustomFilters` (string, nullable — JSON filter predicate)
- `CustomQueries` (Dictionary<string, string>, nullable — named SQL queries)

#### Scenario: Default values are safe
- **WHEN** a new `DataSourceConfig` is created
- **THEN** `ScanViews` is false, `ScanProcedures` is false, `CustomFilters` is null, `CustomQueries` is null

#### Scenario: ScanViews accepted at registration
- **WHEN** registering a DataSourceConfig with `ScanViews: true`
- **THEN** the registry SHALL store and return this value
- **WHEN** the drift worker reads this config
- **THEN** it SHALL invoke `ScanViewsAsync` for this datasource

### Requirement: CustomFilters predicate validation
The `SchemaScannerRegistry.RegisterDataSource` method SHALL validate `CustomFilters` JSON against the defined schema before accepting it.

#### Scenario: Valid filter JSON accepted
- **WHEN** `CustomFilters` is `{ "minColumns": 3 }`
- **THEN** registration succeeds and the filter is applied during scan

#### Scenario: Invalid filter JSON rejected
- **WHEN** `CustomFilters` is `{ "unknownField": true }`
- **THEN** registration returns an error with code "INVALID_FILTER" and a message listing allowed fields

#### Scenario: Filter reduces scan results
- **WHEN** `CustomFilters` is `{ "includeTableRegex": "^order"}` and the database has tables `orders`, `customers`, `products`
- **THEN** the scanner returns only tables matching the regex (e.g., `orders`)

### Requirement: CustomQueries execution
The system SHALL execute named custom queries during the semi-auto build phase and surface their results as `TableSchema` entries for LLM suggestion.

#### Scenario: Named query executed and mapped
- **WHEN** a datasource config has `CustomQueries: { "recent_orders": "SELECT id, customer, total FROM orders WHERE created_at > NOW() - INTERVAL 7 DAY" }`
- **THEN** during the semi-auto build scan, the query is executed and the result columns are returned as a `TableSchema` with `TableName = "query:recent_orders"`

#### Scenario: Non-SELECT query rejected at registration
- **WHEN** `CustomQueries` contains an INSERT/UPDATE/DELETE statement
- **THEN** registration returns an error with code "INVALID_QUERY"
