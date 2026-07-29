## Context

The platform currently has no authentication, no API documentation, raw exception bubbles, sparse test coverage, no data portability, and no rule intelligence. All API endpoints are public, errors return unformatted ASP.NET Core default responses, and tests are integration-only (34 tests, 0 unit tests). Adding these six features in one change requires careful sequencing to avoid conflicting changes.

## Goals / Non-Goals

**Goals:**
- JWT authentication and API key authorization protecting all `/api/*` endpoints
- Swagger/OpenAPI UI at `/swagger` with JWT header support
- Unified `ExceptionMiddleware` returning RFC 7807 Problem Details JSON
- Unit test suite for all service classes (xUnit + NSubstitute)
- JSON export/import API for ontology data (entity types, entities, relationships, rules)
- LLM-powered rule recommendation engine

**Non-Goals:**
- CI/CD pipeline (deferred)
- Role-based access control (simple auth only — authenticated vs. unauthenticated)
- Data export in non-JSON formats (CSV, XML, etc.)
- User management / registration flow (single login endpoint + API key)
- Performance optimization of existing features

## Decisions

1. **JWT over API-Key-only**: JWT provides standard expiration, claims, and Swagger integration. API keys (static tokens in `appsettings.json` or env vars) for MCP/agent access as a fallback. **Alternative considered:** OAuth2 — too heavy for this stage.

2. **Swashbuckle over NSwag**: Lighter, more mature, better XML doc integration. Already the de-facto .NET standard.

3. **ExceptionMiddleware as inline middleware** (not `IExceptionHandler`): More explicit control over response format and logging. .NET 8+ `IExceptionHandler` is an option but inline middleware is simpler and avoids external state concerns.

4. **xUnit + NSubstitute over Moq**: Both the repo and test project already use xUnit. NSubstitute is preferred for its readable Arrange syntax. **Alternative considered:** Moq — more widely known, but NSubstitute aligns better with modern .NET test conventions.

5. **Export as single JSON file per type** (not one giant dump): Separate endpoints for entity types, entities, relationships, rules — each returns/accepts a JSON array. Gives clients flexibility. **Alternative considered:** One monolithic endpoint — simpler API but harder to consume selectively.

6. **Rule recommendation as a dedicated service** (not part of ReasoningService): Keeps concerns separated. Recommender uses the LLM service to analyze entity types + relationships + existing rules, then proposes new rules. **Alternative considered:** Extending ReasoningService — would muddy the reasoning vs. suggestion distinction.

## Risks / Trade-offs

- [JWT secret exposure] → Secret loaded from `JWT_SECRET` env var, never from source control
- [Swagger exposure in production] → Enabled only when `ASPNETCORE_ENVIRONMENT=Development` (or via config toggle)
- [Export file memory pressure] → For large datasets, stream JSON output with `System.Text.Json.Utf8JsonWriter` instead of buffering entire payload
- [Rule recommendation quality] → LLM may produce irrelevant suggestions; user must review/approve before persisting
- [Unit test mocking complexity] → Neo4j service and LLM service use interfaces; stub abstractions with NSubstitute for clean isolation
