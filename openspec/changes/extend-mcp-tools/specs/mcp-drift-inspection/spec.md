## ADDED Requirements

### Requirement: ontology.inspect_drift tool
The MCP Server SHALL expose a read-only `ontology.inspect_drift` tool that returns the current concept-drift status for each registered datasource, plus the timestamp of the most recent scan.

#### Scenario: Inspect drift with no drift detected
- **WHEN** agent calls ontology.inspect_drift({}) on a system where the latest scan reported no drift
- **THEN** returns { datasources: [ { name, status: "healthy", last_check_at } ], summary: { total: N, drifted: 0 } }

#### Scenario: Inspect drift with drift detected
- **WHEN** agent calls ontology.inspect_drift({}) on a system where the latest scan reported drift on datasource "erp_db"
- **THEN** returns { datasources: [ { name: "erp_db", status: "drifted", last_check_at, drift_items: [ { kind, object, change } ] } ], summary: { total: N, drifted: 1 } }

#### Scenario: No scan has ever run
- **WHEN** agent calls ontology.inspect_drift({}) on a system with no prior scan
- **THEN** returns { datasources: [], summary: { total: 0, drifted: 0 }, note: "no_scan_yet" }

### Requirement: Tool is read-only
The `ontology.inspect_drift` tool SHALL NOT trigger a new scan. Triggering a scan SHALL require an explicit REST request to `POST /api/drift/scan`.

#### Scenario: Tool invocation does not start a scan
- **WHEN** agent calls ontology.inspect_drift({})
- **THEN** no DriftDetectionWorker.RunDriftCheckAsync invocation occurs as a side effect of the tool call

### Requirement: Data source is NotificationService
The `ontology.inspect_drift` tool SHALL surface data from `NotificationService`, not directly from Neo4j scan records.

#### Scenario: Notifications are used as the source
- **WHEN** NotificationService has emitted a DriftDetected notification for datasource "erp_db"
- **THEN** the tool response includes the same drift_items that NotificationService recorded
