## ADDED Requirements

### Requirement: Unified exception handling middleware
The system SHALL include middleware that catches all unhandled exceptions and returns a structured JSON error response following RFC 7807 Problem Details format.

#### Scenario: Validation exception returns 400 with problem details
- **WHEN** an endpoint throws an `ArgumentException` or validation failure
- **THEN** the system SHALL return HTTP 400 with a JSON body containing `type`, `title`, `status`, `detail`, and `instance` fields

#### Scenario: Resource not found returns 404
- **WHEN** an endpoint throws a `KeyNotFoundException`
- **THEN** the system SHALL return HTTP 404 with a Problem Details JSON body

#### Scenario: Unhandled exception returns 500
- **WHEN** an endpoint throws an unexpected exception
- **THEN** the system SHALL return HTTP 500 with a Problem Details JSON body, and SHALL log the exception via Serilog

### Requirement: Structured error response schema
All error responses SHALL include at minimum: `type` (URI), `title` (short description), `status` (HTTP status code), `detail` (human-readable explanation), `instance` (request path).

#### Scenario: Error response fields
- **WHEN** an error response is returned
- **THEN** the JSON body SHALL contain `type`, `title`, `status`, `detail`, and `instance` fields
