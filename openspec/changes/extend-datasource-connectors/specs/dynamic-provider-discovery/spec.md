## ADDED Requirements

### Requirement: Plugin-based scanner discovery
The system SHALL support loading `ISchemaScanner` implementations from external assemblies at startup through a plugin discovery mechanism.

#### Scenario: Plugin directory exists
- **WHEN** the platform starts and `DataSourcesConfig.PluginDirectory` exists
- **THEN** `ScannerPluginLoader` scans all `.dll` files in that directory, loads them, discovers types implementing `IScannerPlugin`, invokes `CreateScanner()`, and registers the returned `ISchemaScanner` instances by their `ProviderName` in `SchemaScannerRegistry`

#### Scenario: Plugin directory is empty or missing
- **WHEN** `PluginDirectory` does not exist or contains no DLLs
- **THEN** the plugin loader SHALL complete silently with no registered plugins

#### Scenario: Plugin with duplicate provider name
- **WHEN** two plugins return the same `ProviderName`
- **THEN** the first registered plugin is kept and a warning is emitted; the duplicate is ignored

#### Scenario: Plugin assembly fails to load
- **WHEN** a DLL in the plugin directory is not a valid .NET assembly
- **THEN** the plugin loader SHALL skip it, log an error, and continue scanning remaining files

### Requirement: IScannerPlugin interface
A new `IScannerPlugin` interface SHALL be defined in the `OntologyPlatform.SchemaScanner` namespace.

#### Scenario: Interface contract
- **WHEN** inspecting `IScannerPlugin`
- **THEN** it has `string ProviderName { get; }` and `ISchemaScanner CreateScanner()` members

### Requirement: Plugin isolation
The plugin loader SHALL use a separate `AssemblyLoadContext` for plugin assemblies to avoid version conflicts with the host application.

#### Scenario: Plugin uses different dependency version
- **WHEN** a plugin DLL references a different minor version of `Neo4j.Driver` than the host
- **THEN** both versions load side-by-side without conflict, and the plugin's `ISchemaScanner` functions correctly

### Requirement: Manual plugin reload
The platform SHALL expose a REST endpoint `POST /api/datasources/plugins/reload` that triggers `ScannerPluginLoader.ReloadPlugins()` to re-scan the plugin directory and update registered scanners without restarting the process.

#### Scenario: Reload adds new plugin
- **WHEN** a new plugin DLL is placed in `PluginDirectory` and `POST /api/datasources/plugins/reload` is called
- **THEN** the new scanner becomes available in `SchemaScannerRegistry.SupportedProviders`
