## ADDED Requirements

### Requirement: OpenAPI document generation
The system SHALL generate an OpenAPI 3.1 document at `/openapi/v1.json` describing all REST API endpoints, request schemas, and response schemas.

#### Scenario: OpenAPI endpoint returns valid spec
- **WHEN** a client requests `GET /openapi/v1.json`
- **THEN** it returns a valid OpenAPI 3.1 JSON document listing all endpoints with paths, methods, parameters, and response schemas

#### Scenario: Swagger UI available
- **WHEN** a browser navigates to `/swagger`
- **THEN** it renders Swagger UI loading the spec from `/openapi/v1.json`, with interactive "Try it out" buttons

### Requirement: Schema completeness
Every endpoint response SHALL use a named DTO so that the OpenAPI schema is correctly generated.

#### Scenario: Endpoint returns named DTO
- **WHEN** inspecting the OpenAPI spec for a given endpoint
- **THEN** the response schema references a named component rather than an anonymous type
