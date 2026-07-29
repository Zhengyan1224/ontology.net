## ADDED Requirements

### Requirement: JWT token authentication
The system SHALL authenticate requests to `/api/*` using JWT Bearer tokens. The token SHALL be validated against a configured secret key, issuer, and audience.

#### Scenario: Authenticated request succeeds
- **WHEN** a request is made to `/api/reason` with a valid JWT Bearer token
- **THEN** the system SHALL return a successful response (2xx)

#### Scenario: Missing token returns 401
- **WHEN** a request is made to `/api/reason` without an Authorization header
- **THEN** the system SHALL return HTTP 401 Unauthorized

#### Scenario: Invalid token returns 401
- **WHEN** a request is made to `/api/reason` with an expired or malformed JWT
- **THEN** the system SHALL return HTTP 401 Unauthorized

### Requirement: Login endpoint
The system SHALL provide `POST /api/auth/login` accepting `{ "username": "...", "password": "..." }` and returning `{ "token": "<jwt>" }` upon successful authentication.

#### Scenario: Valid credentials return JWT
- **WHEN** a POST request is sent to `/api/auth/login` with valid credentials
- **THEN** the system SHALL return HTTP 200 with a JSON body containing a `token` field

#### Scenario: Invalid credentials return 401
- **WHEN** a POST request is sent to `/api/auth/login` with invalid credentials
- **THEN** the system SHALL return HTTP 401 Unauthorized

### Requirement: API key authorization for MCP/agent access
The system SHALL support `X-Api-Key` header as an alternative to JWT for automated clients and MCP tools. API keys SHALL be configured in `appsettings.json` or `API_KEYS` environment variable.

#### Scenario: Valid API key grants access
- **WHEN** a request is made to `/api/reason` with `X-Api-Key` header matching a configured key
- **THEN** the system SHALL return a successful response (2xx)

#### Scenario: Invalid API key returns 401
- **WHEN** a request is made to `/api/reason` with `X-Api-Key` header not matching any configured key
- **THEN** the system SHALL return HTTP 401 Unauthorized

### Requirement: Health endpoint is public
The system SHALL allow unauthenticated access to `GET /api/health` for monitoring purposes.

#### Scenario: Health check without auth
- **WHEN** a request is made to `/api/health` without any credentials
- **THEN** the system SHALL return a successful response (2xx)

### Requirement: Swagger endpoint is public
The system SHALL allow unauthenticated access to `/swagger/*` for API documentation.

#### Scenario: Swagger UI without auth
- **WHEN** a browser navigates to `/swagger` without any credentials
- **THEN** the system SHALL serve the Swagger UI page
