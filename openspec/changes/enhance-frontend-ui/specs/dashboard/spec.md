## ADDED Requirements

### Requirement: Dashboard as default landing page
The system SHALL display a dashboard page when the application loads, showing platform statistics, recent decisions, drift status, and notification summary.

#### Scenario: Dashboard shows key metrics
- **WHEN** the dashboard loads
- **THEN** it displays stats cards for total entity types, active rules, total relationships, and total instances, each sourced from the respective /api/* endpoint

#### Scenario: Recent decisions list
- **WHEN** the dashboard loads
- **THEN** it shows the 5 most recent audit records (from /api/audit/recent or /api/audit range) with decision_id, question preview, confidence, and timestamp

#### Scenario: Drift status widget
- **WHEN** the dashboard loads
- **THEN** it shows a drift summary: total datasources, number with drift detected, and a link to the datasource manager page

#### Scenario: Notification badge count synced
- **WHEN** the dashboard loads
- **THEN** the notification badge count reflects the current notification count from NotificationService
