## ADDED Requirements

### Requirement: Oracle connector support
The system SHALL provide an `ISchemaScanner` implementation for Oracle databases using `Oracle.ManagedDataAccess`. The scanner SHALL read tables, columns, primary keys, foreign keys, views, and stored procedures through Oracle system views.

#### Scenario: Scan Oracle schema
- **WHEN** `OracleSchemaScanner.ScanAsync` is called with a valid Oracle `DataSourceConfig`
- **THEN** it returns a `List<TableSchema>` populated from `ALL_TABLES`, `ALL_TAB_COLUMNS`, `ALL_CONSTRAINTS`, and `ALL_CONS_COLUMNS`

#### Scenario: Oracle views scanned separately
- **WHEN** `OracleSchemaScanner.ScanViewsAsync` is called
- **THEN** it returns `List<ViewSchema>` populated from `ALL_VIEWS` and `ALL_TAB_COLUMNS where table_name is a view`

#### Scenario: Oracle procedures scanned separately
- **WHEN** `OracleSchemaScanner.ScanProceduresAsync` is called
- **THEN** it returns `List<ProcedureSchema>` with object_name, argument count, and argument types from `ALL_PROCEDURES` and `ALL_ARGUMENTS`

#### Scenario: Oracle connection test
- **WHEN** `TestConnectionAsync` is called with valid credentials
- **THEN** it opens a connection and returns true
- **WHEN** called with invalid credentials
- **THEN** it returns false without throwing

### Requirement: Provider name registration
The Oracle scanner SHALL register with `Provider = "oracle"` in `SchemaScannerRegistry`.

#### Scenario: Resolve Oracle scanner
- **WHEN** `SchemaScannerRegistry.GetScanner("oracle")` is called
- **THEN** it returns the `OracleSchemaScanner` instance
