## ADDED Requirements

### Requirement: Full datasource management page
The builder page SHALL be redesigned as a full datasource manager with tabs for listing, registering, scanning, and viewing datasource details.

#### Scenario: Datasource list
- **WHEN** the datasource manager loads
- **THEN** it shows a table of all registered datasources with columns: name, provider, connection status, last scan at, drift status (healthy/drifted/error), view/procedure scan toggles, and actions

#### Scenario: Register new datasource
- **WHEN** user clicks "+ 新增数据源"
- **THEN** a multi-step form is shown: step 1 selects provider (PostgreSQL/MySQL/SQL Server/Oracle/MongoDB), step 2 enters connection string and optional schema, step 3 configures toggles (ScanViews, ScanProcedures, DriftScanEnabled) and custom filters/queries; the registration is submitted to `POST /api/datasources/register`

#### Scenario: Datasource detail view
- **WHEN** user clicks on a datasource row
- **THEN** the detail view shows: connection configuration, scan results (tables, views, procedures), custom query definitions, filter predicates, and the last scan result summary

#### Scenario: Manual scan trigger
- **WHEN** user clicks "立即扫描" on a datasource
- **THEN** a scan is triggered via `POST /api/datasources/{id}/scan` and results are displayed in the detail view

#### Scenario: Plugin reload
- **WHEN** user clicks "重新加载插件"
- **THEN** `POST /api/datasources/plugins/reload` is called and the supported providers list refreshes

#### Scenario: Datasource removal
- **WHEN** user clicks "删除" on a datasource
- **THEN** a confirmation dialog appears, and on confirm the datasource is removed via `DELETE /api/datasources/{id}`
