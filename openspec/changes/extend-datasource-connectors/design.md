## Context

The existing scanner layer (`SchemaScanner/`) has a clean ADO.NET class hierarchy:

- `ISchemaScanner` interface with `ScanAsync()` returning `List<TableSchema>`
- `AdoSchemaScannerBase` abstract class implementing shared `information_schema` queries for columns and foreign keys
- Three concrete scanners (`PostgresSchemaScanner`, `MySqlSchemaScanner`, `SqlServerSchemaScanner`) providing `LoadTablesAsync`, `TestConnectionAsync`, `DefaultSchema`, and `AddParam`
- `SchemaScannerRegistry` managing data source configs and resolving scanners by provider name
- `DriftDetectionWorker` scanning datasources periodically and diffing tables against ontology

All three existing providers are relational and ADO.NET-compatible. MongoDB requires a fundamentally different approach (no `DbConnection`, no SQL, no `information_schema`). Oracle supports ADO.NET through `Oracle.ManagedDataAccess` but its system views (`ALL_TABLES`, `ALL_TAB_COLUMNS`, `ALL_CONSTRAINTS`, `ALL_PROCEDURES`) differ substantially from the SQL standard `information_schema` used by the other three.

The `SemiAutoBuilderService` currently consumes only `List<TableSchema>` and has no awareness of views or stored procedures. The `DataSourceConfig` model has basic `IncludeTables`/`ExcludeTables` string lists with no regex or predicate support.

## Goals / Non-Goals

**Goals:**
- Oracle scanner with full table, column, FK, PK, view, and procedure scanning.
- MongoDB scanner with collection enumeration, document sampling, and BSON-to-flat-schema conversion.
- View and procedure scanning on all ADO.NET scanners (PostgreSQL, MySQL, SQL Server, Oracle).
- Plugin system: `IScannerPlugin` interface + `ScannerPluginLoader` that loads assemblies from a configurable directory.
- `DataSourceConfig` gains `ScanViews`, `ScanProcedures`, `CustomFilters` (JSON predicate), and `CustomQueries` (named SQL templates).
- `SemiAutoBuilderService` upgraded to handle `ViewSchema`, `ProcedureSchema`, and custom query results.
- Drift detection extends to views and procedures.
- All changes are non-breaking: existing scanners compile without modifications.

**Non-Goals:**
- Changing the existing `ISchemaScanner.ScanAsync` return type from `List<TableSchema>`. New scan methods are additive.
- Adding a real-time CDC (Change Data Capture) stream connector.
- Connectors for non-relational databases beyond MongoDB (Cassandra, Redis, etc.).
- Full SQL dialect support for stored procedure bodies (parameter names/signatures only).

## Decisions

### Decision 1: Add new scan methods to `ISchemaScanner` with default no-op implementations
**Choice**: Three new methods on `ISchemaScanner`:
```csharp
Task<List<ViewSchema>> ScanViewsAsync(DataSourceConfig source, CancellationToken ct = default);
Task<List<ProcedureSchema>> ScanProceduresAsync(DataSourceConfig source, CancellationToken ct = default);
Task<List<TableSchema>> ScanCustomQueryAsync(string queryName, string sql, DataSourceConfig source, CancellationToken ct = default);
```
Each has a default implementation returning an empty list, so existing scanners compile without changes. `AdoSchemaScannerBase` overrides them with `information_schema` queries; `OracleScanner` overrides with its own queries.

**Rationale**: Interface evolution without breaking changes; each provider can opt in independently.
**Alternatives considered**: Separate `IViewScanner`/`IProcedureScanner` interfaces — rejected (too fragmented for a 6-scanner ecosystem).

### Decision 2: MongoDB scanner uses a separate `NoSqlScannerBase` with document sampling
**Choice**: `MongoSchemaScanner` inherits from a new abstract `NoSqlScannerBase : ISchemaScanner` that provides:
- `ConnectAsync(DataSourceConfig)` using `MongoClient` from connection string
- `SampleDocumentsAsync(IMongoCollection, int sampleSize = 100)` to infer column types by BSON type mapping
- All `ScanViewsAsync`/`ScanProceduresAsync` return empty by default (NoSQL has no views/procedures in the relational sense)

The `Provider` property returns `"mongodb"`.

**Rationale**: MongoDB.Driver has no `DbConnection` or `IDbCommand`, so it cannot share `AdoSchemaScannerBase`. A standalone base avoids forcing `DbConnection`-shaped abstractions on non-ADO.NET drivers.
**Alternatives considered**: Force `MongoClient` behind `DbConnection` wrapper — rejected as leaky abstraction.

### Decision 3: Oracle scanner as `AdoSchemaScannerBase` subclass with overridden query methods
**Choice**: `OracleSchemaScanner` overrides `LoadTablesAsync`, `LoadColumnsAsync`, `LoadForeignKeysAsync`, `LoadViewsAsync`, `LoadProceduresAsync` with Oracle-specific queries using `ALL_TABLES`, `ALL_TAB_COLUMNS`, `ALL_CONSTRAINTS`, `ALL_CONS_COLUMNS`, `ALL_PROCEDURES`. `DefaultSchema()` returns the connected user name.

**Rationale**: Oracle supports `Oracle.ManagedDataAccess` which exposes a standard `DbConnection` — the ADO.NET base class works perfectly.
**Alternatives considered**: Separate `OracleScannerBase` — unnecessary complexity.

### Decision 4: Plugin discovery via assembly scanning, not MEF or convention-based
**Choice**: `ScannerPluginLoader` scans `scanner-plugins/` (configurable via `DataSourcesConfig.PluginDirectory`) for `.dll` files, loads them via `Assembly.LoadFrom`, finds types implementing `IScannerPlugin`, and registers the returned `ISchemaScanner` instances into `SchemaScannerRegistry`.

`IScannerPlugin` interface:
```csharp
public interface IScannerPlugin { string ProviderName { get; } ISchemaScanner CreateScanner(); }
```

**Rationale**: Simple, testable, no external DI framework dependency. Convention-based (name starts with "Scanner") is too fragile for third-party packs.
**Alternatives considered**: MEF (`System.ComponentModel.Composition`) — rejected as heavy for this use case; NuGet package references — harder to distribute; Reflection-only scanning — avoided for not allowing dynamic updates.

### Decision 5: `CustomFilters` as JSON string with explicit schema
**Choice**: `DataSourceConfig.CustomFilters` is a JSON string with a defined schema:
```json
{ "includeTableRegex": "^(order|customer).*", "excludeTableRegex": ".*_archive", "minColumns": 3, "maxColumns": 200 }
```
Parsed by a `FilterPredicate` helper into a delegate `Func<TableSchema, bool>` applied after scanning.

**Rationale**: Configuration-driven, no code changes needed per filter. The schema is validated at data source registration.
**Alternatives considered**: Lambda expressions stored as strings — security risk; C# script evaluation — fragile and slow.

### Decision 6: `CustomQueries` as named SQL in config, executed during semi-auto build
**Choice**: `DataSourceConfig.CustomQueries` is a dictionary `Dictionary<string, string>`. Each entry is a named query (e.g., `"recent_orders": "SELECT * FROM orders WHERE created_at > NOW() - INTERVAL 7 DAY"`) that gets executed and the result columns mapped to a `TableSchema` for the LLM suggestion pipeline.

**Rationale**: Lets domain experts inject business-relevant data without creating permanent views.
**Alternatives considered**: Raw SQL in API call — repeating; stored procedures with reflection — harder to document.

### Decision 7: Drift detection extends to views/procedures via the same snapshot/diff pattern
**Choice**: `DriftDetectionWorker` calls `ScanViewsAsync` and `ScanProceduresAsync` when `source.ScanViews` / `source.ScanProcedures` is true. The diff logic serializes views and procedures alongside tables into the drift comparison JSON. The `SemiAutoBuilderService.DetectDriftAsync` overload accepts the extended schema set.

**Rationale**: Single drift concept; views and procedures are first-class ontology candidates. Drift notifications already have a `Detail` field for the change summary.
**Alternatives considered**: Separate drift pipelines — wasted duplication.

## Risks / Trade-offs

- **[MongoDB schema inference may be imprecise]** → Document sampling is best-effort; the tool returns `confidence` per column for the LLM to evaluate. Mixed types within a single collection column are reported as `"mixed"` type.
- **[Plugin DLL version conflicts]** → `ScannerPluginLoader` loads assemblies into a separate `AssemblyLoadContext` to avoid version conflicts with the host app. Documented in `plugins/README.md`.
- **[Custom SQL injection through config]** → `CustomQueries` values are validated at registration time: only `SELECT` statements allowed, only read operations. Connection strings are scoped per datasource with config-read-only role preference.
- **[Oracle driver licensing]** → `Oracle.ManagedDataAccess` is MIT-licensed; no licensing concern.
- **[View/Procedure name collisions]** → Names are prefixed: `view:order_summary`, `proc:calculate_tax` to avoid clashes with table names in the ontology.

## Migration Plan

1. Add `ViewSchema`/`ProcedureSchema` models, update `ISchemaScanner` with no-op default methods — existing tests continue to pass.
2. Implement `OracleSchemaScanner` (full ADO.NET loop) with tests against a mock or testcontainers-oracle.
3. Implement `MongoSchemaScanner` (non-ADO.NET) with tests against a mock or testcontainers-mongo.
4. Add view/procedure support to existing scanners (`PostgresSchemaScanner`, `MySqlSchemaScanner`, `SqlServerSchemaScanner`).
5. Implement `IScannerPlugin` + `ScannerPluginLoader`; add `PluginDirectory` to config.
6. Extend `DataSourceConfig` with new fields; add validation in `SchemaScannerRegistry.RegisterDataSource`.
7. Extend `SemiAutoBuilderService` with overloads; extend `DriftDetectionWorker`.
8. Wire everything in `Program.cs`.
9. Integration tests: register each new provider (mock), scan, build suggestions.
10. Rollback: revert change branch; existing scanners and data sources are unmodified.

## Open Questions

1. **Oracle connection string format**: Should we assume Oracle Managed Data Access (ODP.NET) format or also support Oracle Developer Tools for VS? Decision: ODP.NET core format only for v1.
2. **MongoDB sampling strategy**: 100 random documents vs `aggregate([{ $sample: { size: N } }])` vs first N documents? Design picks `$sample` for uniform distribution.
3. **Plugin signing**: Should plugins require strong-name signing? Deferring to operator choice; the `AssemblyLoadContext` boundary provides basic isolation.
4. **Testcontainers support**: Integration tests for Oracle and MongoDB use Testcontainers (as done for Neo4j). Requires Docker. Verify test infrastructure before task breakdown.
