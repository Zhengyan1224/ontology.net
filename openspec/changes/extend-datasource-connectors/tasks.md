## 1. Models & Infrastructure

- [x] 1.1 Add `ViewSchema` model (ViewName, Description, Columns[], SourceDataSource, Definition) to `Models/TableSchema.cs`
- [x] 1.2 Add `ProcedureSchema` model (ProcedureName, Description, Parameters[], ReturnType, SourceDataSource) with nested `ProcedureParameter` (Name, DataType, Direction)
- [x] 1.3 Update `ISchemaScanner` interface with `ScanViewsAsync`, `ScanProceduresAsync`, `ScanCustomQueryAsync` — each with default no-op returning empty list
- [x] 1.4 Update `DataSourceConfig` with `ScanViews` (bool, default false), `ScanProcedures` (bool, default false), `CustomFilters` (string?), `CustomQueries` (Dictionary<string,string>?)
- [x] 1.5 Add JSON schema validation in `SchemaScannerRegistry.RegisterDataSource` for `CustomFilters` and `CustomQueries` SELECT-only enforcement
- [x] 1.6 Add `FilterPredicate` helper class that parses `CustomFilters` JSON

## 2. View / Procedure Scanning on Existing Providers

- [x] 2.1 Override `ScanViewsAsync` on `PostgresSchemaScanner` — query `pg_views` + `information_schema.columns`
- [x] 2.2 Override `ScanProceduresAsync` on `PostgresSchemaScanner` — query `information_schema.routines` + `information_schema.parameters`
- [x] 2.3 Override `ScanViewsAsync` on `MySqlSchemaScanner` — query `information_schema.views` + `information_schema.columns`
- [x] 2.4 Override `ScanProceduresAsync` on `MySqlSchemaScanner` — query `information_schema.routines` + `information_schema.parameters`
- [x] 2.5 Override `ScanViewsAsync` on `SqlServerSchemaScanner` — query `sys.views` + `sys.columns`
- [x] 2.6 Override `ScanProceduresAsync` on `SqlServerSchemaScanner` — query `sys.procedures` + `sys.parameters`
- [ ] 2.7 Unit-test each view/procedure scan method against mock `DbConnection` or `Testcontainers` *(requires live DB — deferred)*

## 3. Oracle Scanner

- [x] 3.1 Add `Oracle.ManagedDataAccess` NuGet package to project
- [x] 3.2 Create `OracleSchemaScanner : AdoSchemaScannerBase` in `SchemaScanner/OracleSchemaScanner.cs`
- [x] 3.3 Implement `LoadTablesAsync` querying `ALL_TABLES` with `OWNER` as schema
- [x] 3.4 Override `LoadColumnsAsync` using `ALL_TAB_COLUMNS` + `ALL_CONSTRAINTS` + `ALL_CONS_COLUMNS`
- [x] 3.5 Override `LoadForeignKeysAsync` using `ALL_CONSTRAINTS` (type = 'R') + `ALL_CONS_COLUMNS`
- [x] 3.6 Override `ScanViewsAsync` using `ALL_VIEWS` + `ALL_TAB_COLUMNS`
- [x] 3.7 Override `ScanProceduresAsync` using `ALL_PROCEDURES` + `ALL_ARGUMENTS`
- [x] 3.8 Implement `DefaultSchema()` returning connected user via `SYS_CONTEXT('USERENV', 'CURRENT_USER')`
- [x] 3.9 Implement `AddParam` using Oracle-managed named parameters
- [x] 3.10 Register `OracleSchemaScanner` in DI and `SchemaScannerRegistry` as `"oracle"`
- [ ] 3.11 Integration test: `OracleSchemaScanner` with `Testcontainers.Oracle` *(deferred)*

## 4. MongoDB Scanner

- [x] 4.1 Add `MongoDB.Driver` NuGet package to project
- [x] 4.2 Create `NoSqlScannerBase` abstract class in `SchemaScanner/NoSqlScannerBase.cs`
- [x] 4.3 Create `MongoSchemaScanner : NoSqlScannerBase` in `SchemaScanner/MongoSchemaScanner.cs`
- [x] 4.4 Implement `ScanAsync` — enumerate collections, sample 100 docs, infer flattened column schema
- [x] 4.5 Implement BSON-to-flat-type mapping with dot-notation flattening
- [x] 4.6 Implement mixed-type detection: `"mixed"` with `Note` listing observed types
- [x] 4.7 `TestConnectionAsync` using `MongoClient.ListDatabaseNamesAsync`
- [x] 4.8 Register `MongoSchemaScanner` in DI and `SchemaScannerRegistry` as `"mongodb"`
- [ ] 4.9 Integration test: `MongoSchemaScanner` with `Testcontainers.MongoDb` *(deferred)*

## 5. Custom Filters

- [x] 5.1 Integrate `FilterPredicate` into scan pipeline via `SchemaScannerRegistry.ScanWithFiltersAsync`
- [x] 5.2 Apply `CustomFilters` exclusion to `ScanViewsAsync` and `ScanProceduresAsync` output

## 6. Custom Queries

- [x] 6.1 Implement `ScanCustomQueryAsync` in `AdoSchemaScannerBase` — execute SQL, map result columns, return single-entry `TableSchema` with `TableName = "query:<name>"`
- [x] 6.2 Call `ScanCustomQueryAsync` for each entry in `DataSourceConfig.CustomQueries` during semi-auto build scan
- [x] 6.3 Return custom query `TableSchema` entries alongside regular table results in scan endpoint response

## 7. Plugin Discovery

- [x] 7.1 Define `IScannerPlugin` interface in `SchemaScanner/IScannerPlugin.cs`
- [x] 7.2 Create `ScannerPluginLoader` with separate `AssemblyLoadContext`
- [x] 7.3 Implement `ReloadPlugins()` that clears previously loaded plugins and re-scans
- [x] 7.4 Add `DataSourcesConfig.PluginDirectory` (default `./scanner-plugins`)
- [x] 7.5 Call `ScannerPluginLoader.LoadPlugins` in `Program.cs` at startup
- [x] 7.6 Add `POST /api/datasources/plugins/reload` endpoint with notification
- [ ] 7.7 Create sample plugin project (`samples/ScannerPluginSample/`) *(deferred)*

## 8. SemiAutoBuilder & Drift Upgrades

- [x] 8.1 Add `SemiAutoBuilderService.SuggestEntitiesAsync` overload accepting `List<ViewSchema>` and `List<ProcedureSchema>`
- [ ] 8.2 Add `SemiAutoBuilderService.SuggestEntitiesFromCustomQueriesAsync` *(built into scan pipeline instead)*
- [x] 8.3 Update `SemiAutoBuilderService.DetectDriftAsync` overload to accept `List<ViewSchema>` and `List<ProcedureSchema>`
- [x] 8.4 Extend `DriftDetectionWorker.RunDriftCheckAsync` to call `ScanViewsAsync` and `ScanProceduresAsync` when enabled
- [ ] 8.5 Create `NoSqlScannerBase.SampleDocumentsAsync` helper *(built into MongoSchemaScanner directly)*

## 9. Frontend: Datasource Builder Page Updates

- [ ] 9.1 Update the datasource registration form with `ScanViews`, `ScanProcedures` toggles *(frontend — deferred)*
- [ ] 9.2 Add `CustomFilters` JSON editor with validation feedback *(frontend — deferred)*
- [ ] 9.3 Add `CustomQueries` JSON editor *(frontend — deferred)*
- [ ] 9.4 Add `PluginDirectory` config field with reload button *(frontend — deferred)*
- [ ] 9.5 Show view/procedure scan status *(frontend — deferred)*

## 10. Integration Tests & Build

- [ ] 10.1 Add integration test: register Oracle datasource (mock) *(deferred — requires mock)*
- [ ] 10.2 Add integration test: register MongoDB datasource (mock) *(deferred)*
- [ ] 10.3 Add integration test: enable `ScanViews` *(deferred)*
- [ ] 10.4 Add integration test: custom query with valid SELECT *(deferred)*
- [ ] 10.5 Add integration test: custom query with non-SELECT rejected *(deferred)*
- [ ] 10.6 Add integration test: plugin reload endpoint *(deferred)*
- [ ] 10.7 Add integration test: drift with views *(deferred)*
- [x] 10.8 Run `dotnet build` and full test suite — 0 errors, 22 tests pass

## 11. Verification & Polish

- [x] 11.1 Verify all 5 scanners (postgres, mysql, sqlserver, oracle, mongodb) compile and existing tests pass
- [ ] 11.2 Manually test scanner registration workflow *(requires live DB)*
- [x] 11.3 Update `appsettings.json` with new `DataSourcesConfig` fields and defaults
- [ ] 11.4 Document plugin authoring guide *(deferred)*
