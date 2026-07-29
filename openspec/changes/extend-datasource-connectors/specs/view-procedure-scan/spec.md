## ADDED Requirements

### Requirement: View scanning support
The `ISchemaScanner` interface SHALL expose `ScanViewsAsync(DataSourceConfig, CancellationToken)` with a default no-op implementation returning an empty list. All ADO.NET-based scanners SHALL override it to query `information_schema.views` (or equivalent) for view name, column definitions, and description.

#### Scenario: Scan views on PostgreSQL
- **WHEN** `PostgresSchemaScanner.ScanViewsAsync` is called
- **THEN** it returns `List<ViewSchema>` resolved from `information_schema.views` and `information_schema.columns` filtered by table_type = 'VIEW'

#### Scenario: Scan views on SQL Server
- **WHEN** `SqlServerSchemaScanner.ScanViewsAsync` is called
- **THEN** it returns `List<ViewSchema>` resolved from `sys.views` joined with `sys.columns`

#### Scenario: Scan views on MySQL
- **WHEN** `MySqlSchemaScanner.ScanViewsAsync` is called
- **THEN** it returns `List<ViewSchema>` resolved from `information_schema.views` and `information_schema.columns`

#### Scenario: Views disabled by config
- **WHEN** `DataSourceConfig.ScanViews` is false (default)
- **THEN** neither `ScanAsync` nor the drift worker SHALL invoke `ScanViewsAsync`

### Requirement: Stored procedure scanning support
The `ISchemaScanner` interface SHALL expose `ScanProceduresAsync(DataSourceConfig, CancellationToken)` with a default no-op implementation. ADO.NET scanners SHALL override it to query procedure names, parameter names, parameter types, and return type signature.

#### Scenario: Scan procedures on PostgreSQL
- **WHEN** `PostgresSchemaScanner.ScanProceduresAsync` is called
- **THEN** it returns `List<ProcedureSchema>` from `information_schema.routines` and `information_schema.parameters`

#### Scenario: Scan procedures on SQL Server
- **WHEN** `SqlServerSchemaScanner.ScanProceduresAsync` is called
- **THEN** it returns `List<ProcedureSchema>` from `sys.procedures` and `sys.parameters`

#### Scenario: Scan procedures on MySQL
- **WHEN** `MySqlSchemaScanner.ScanProceduresAsync` is called
- **THEN** it returns `List<ProcedureSchema>` from `information_schema.routines` and `information_schema.parameters`

#### Scenario: Procedures disabled by config
- **WHEN** `DataSourceConfig.ScanProcedures` is false (default)
- **THEN** neither the drift worker nor the manual scan endpoint invokes `ScanProceduresAsync`

### Requirement: ViewSchema and ProcedureSchema models
The system SHALL define `ViewSchema` and `ProcedureSchema` model classes alongside `TableSchema`.

#### Scenario: ViewSchema shape
- **WHEN** inspecting `ViewSchema`
- **THEN** it has `ViewName`, `Description`, `Columns[]`, `SourceDataSource`, and `Definition` (the view SQL text)

#### Scenario: ProcedureSchema shape
- **WHEN** inspecting `ProcedureSchema`
- **THEN** it has `ProcedureName`, `Description`, `SourceDataSource`, `Parameters[]` (each with Name, DataType, Direction), and `ReturnType`
