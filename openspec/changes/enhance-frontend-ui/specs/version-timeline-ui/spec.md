## ADDED Requirements

### Requirement: Version timeline visualization
The health page SHALL display a visual timeline of ontology version snapshots with expandable diff sections and a rollback button.

#### Scenario: Timeline shows snapshots
- **WHEN** the version timeline loads
- **THEN** it displays version snapshots as a vertical timeline with tag, description, timestamp, and creator for each entry, sourced from `GET /api/versions`

#### Scenario: Expandable diff view
- **WHEN** user clicks on a version entry
- **THEN** the diff from the previous version is loaded from `ontology.version_diff` MCP tool (or a dedicated REST endpoint) and displayed as a collapsible list of ADD/MODIFY/DEPRECATE changes grouped by object type

#### Scenario: Rollback button
- **WHEN** user clicks "回滚到此版本" on a version entry
- **THEN** a confirmation dialog appears, and on confirm a rollback request is sent to `POST /api/versions/{tag}/rollback`

#### Scenario: Rollback creates notification
- **WHEN** rollback succeeds
- **THEN** a notification is created and the timeline is refreshed to show the new snapshot created by the rollback
