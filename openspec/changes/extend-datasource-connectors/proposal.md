## Why

The platform currently supports PostgreSQL, MySQL, and SQL Server via ADO.NET `information_schema` queries. Enterprise deployments frequently use Oracle and MongoDB, and many databases host business logic in views and stored procedures that are invisible to the current scanner. Additionally, the scanner registry requires compile-time registration of every provider, making it hard to add or share connectors without rebuilding the entire platform.

## What Changes

- **Oracle connector** (`Oracle.ManagedDataAccess`): full table, column, primary key, foreign key, view, and stored procedure signature scanning through Oracle's `ALL_TABLES`/`ALL_TAB_COLUMNS`/`ALL_CONSTRAINTS`/`ALL_PROCEDURES` views.
- **MongoDB connector** (`MongoDB.Driver`): collection and document schema inference (sample N documents → BSON field types → flattened `ColumnSchema[]`). Not ADO.NET-based — uses a standalone base `NoSqlScannerBase`.
- **View and stored procedure scanning**: `LoadViewsAsync` and `LoadProceduresAsync` added to `ISchemaScanner` and all ADO.NET scanners; output stored as new `ViewSchema`/`ProcedureSchema` models alongside `TableSchema`.
- **Advanced filtering**: `DataSourceConfig` gains `CustomFilters` (JSON predicate for include/exclude by regex or column count), `CustomQueries` (named SQL templates for ad-hoc ontology injection), and `ScanViews`/`ScanProcedures` booleans (default false).
- **Dynamic provider discovery**: new `IScannerPlugin` interface + `ScannerPluginLoader` that scans a `scanner-plugins/` directory for assemblies implementing `IScannerPlugin` and loads them at startup without recompilation.
- **SemiAutoBuilderService** upgraded to emit `ViewSuggestion` and `ProcedureSuggestion` alongside existing `EntitySuggestion`, and to accept custom query results as pseudo-tables.

## Capabilities

### New Capabilities
- `oracle-connector`: Oracle database scanner (ADO.NET-based, `Oracle.ManagedDataAccess`)
- `mongodb-connector`: MongoDB scanner (non-ADO.NET, `MongoDB.Driver`)
- `view-procedure-scan`: Scan views and stored procedures alongside tables
- `advanced-scan-filters`: Extended `DataSourceConfig` with custom filters, custom queries, per-scope toggles (`ScanViews`, `ScanProcedures`)
- `dynamic-provider-discovery`: Plugin-based scanner assembly loading at startup

### Modified Capabilities
- `semi-auto-building`: Extend `SemiAutoBuilderService` to accept `ViewSchema`/`ProcedureSchema` and custom query results for LLM suggestion; add new suggestion types
- `consistency-audit`: Extend `DriftDetectionWorker` to detect drift on views/procedures; views/procedures participate in the scheduled and manual drift scan pipeline

## Impact

- **Code**:
  - `ISchemaScanner.cs` — add `ScanViewsAsync`, `ScanProceduresAsync` with default no-op implementations; existing scanners unchanged
  - `Models/TableSchema.cs` — add `ViewSchema` and `ProcedureSchema` classes
  - New `NoSqlScannerBase` abstract base class for non-ADO.NET scanners (MongoDB)
  - `SchemaScannerRegistry.cs` — add plugin discovery path alongside compile-time registration; new `ReloadPlugins()` method
  - `DataSourcesConfig` — add `CustomFilters`, `CustomQueries`, `ScanViews`, `ScanProcedures` fields
  - `SemiAutoBuilderService.cs` — add overloads accepting `List<ViewSchema>`/`List<ProcedureSchema>` and custom query results
  - `DriftDetectionWorker.cs` — scan views/procedures if enabled; diff views and procedures
  - `Program.cs` — register new scanners, plugin loader
- **Dependencies**:
  - `Oracle.ManagedDataAccess` NuGet (or `Oracle.ManagedDataAccess.Core`)
  - `MongoDB.Driver` NuGet
- **No BREAKING changes**: `ISchemaScanner` additions have default empty implementations → existing scanners compile without changes
