## Why

Platform lacks authentication, API documentation, standardized error handling, unit test coverage, data portability, and rule intelligence — all necessary for production readiness and developer productivity.

## What Changes

1. **JWT Authentication**: Protect all `/api/*` endpoints with token-based auth, add login endpoint, API key support for MCP/agent access.
2. **Swagger/OpenAPI**: Integrate Swagger UI at `/swagger` with JWT support, document all endpoints with XML comments.
3. **Error Handling Middleware**: Unified `ExceptionMiddleware` returning structured JSON error responses (RFC 7807 Problem Details).
4. **Unit Tests**: Comprehensive unit test coverage for all service classes using xUnit + NSubstitute.
5. **Data Export/Import**: JSON export/import of all ontology data (entity types, entities, relationships, rules) via new API endpoints.
6. **Rule Recommendation Engine**: LLM-powered rule suggestions based on existing entity types, relationships, and data patterns.

## Capabilities

### New Capabilities
- `user-auth`: JWT authentication and API key authorization for all API endpoints
- `swagger-docs`: OpenAPI/Swagger documentation with interactive UI
- `error-handling`: Unified exception handling middleware with Problem Details responses
- `data-portability`: JSON export/import endpoints for ontology data
- `rule-recommendation`: LLM-powered rule suggestion engine based on ontology context

### Modified Capabilities
*(none — no existing specs)*

## Impact

- **Dependencies added**: `Microsoft.AspNetCore.Authentication.JwtBearer`, `Swashbuckle.AspNetCore`, `NSubstitute`
- **Code affected**: All `api.Map*` endpoints need `[Authorize]` or `AllowAnonymous` attributes; new middleware pipeline; new service classes for export/import and rule recommendation
- **Configuration**: `appsettings.json` needs JWT section (`Issuer`, `Audience`, `SecretKey`), Swagger section
