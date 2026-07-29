## ADDED Requirements

### Requirement: Swagger UI at /swagger
The system SHALL serve an interactive Swagger/OpenAPI UI at the `/swagger` endpoint when `ASPNETCORE_ENVIRONMENT` is `Development`.

#### Scenario: Swagger UI renders in development
- **WHEN** a browser navigates to `/swagger` with `ASPNETCORE_ENVIRONMENT=Development`
- **THEN** the system SHALL return an HTML page with Swagger UI

#### Scenario: Swagger disabled in production
- **WHEN** a browser navigates to `/swagger` with `ASPNETCORE_ENVIRONMENT=Production`
- **THEN** the system SHALL return HTTP 404 Not Found

### Requirement: XML documentation comments on endpoints
The system SHALL include XML documentation comments from controller/endpoint code in the generated OpenAPI spec, providing descriptions for all API endpoints, parameters, and response types.

#### Scenario: Endpoint description appears in Swagger
- **WHEN** a user views the Swagger UI for an endpoint that has XML doc comments
- **THEN** the endpoint SHALL display the summary and parameter descriptions from the code comments

### Requirement: JWT authorization in Swagger UI
The Swagger UI SHALL include an "Authorize" button that accepts a JWT Bearer token and includes it in all subsequent API requests.

#### Scenario: Authorize button present
- **WHEN** a user opens Swagger UI
- **THEN** the page SHALL display an "Authorize" button for entering a JWT Bearer token
