## 1. JWT Authentication

- [x] 1.1 Add `Microsoft.AspNetCore.Authentication.JwtBearer` NuGet package
- [x] 1.2 Add JWT config section to `appsettings.json` (`Jwt:Secret`, `Jwt:Issuer`, `Jwt:Audience`)
- [x] 1.3 Create `Services/Auth/JwtConfig.cs` record for JWT configuration
- [x] 1.4 Create `Services/Auth/ApiKeyAuthenticationHandler.cs` — custom handler for `X-Api-Key` header
- [x] 1.5 Create `Services/Auth/ApiKeyConfig.cs` — load API keys from config/env var
- [x] 1.6 Create `Services/Auth/UserStore.cs` — static/simple credential validation (username/password) for login
- [x] 1.7 Configure JWT + API Key auth in `Program.cs`: add both schemes, set default to JWT, fallback to API Key
- [x] 1.8 Add `POST /api/auth/login` endpoint returning JWT token
- [x] 1.9 Add `AllowAnonymous` to `/api/health`, `/swagger`, `/metrics` endpoints
- [x] 1.10 Update MCP tool registration to include `X-Api-Key` header support

## 2. Swagger/OpenAPI

- [x] 2.1 Add `Swashbuckle.AspNetCore` NuGet package
- [x] 2.2 Enable XML documentation generation in `.csproj`
- [x] 2.3 Add XML doc comments to all existing API endpoint methods (summary, params, returns)
- [x] 2.4 Configure Swagger in `Program.cs`: add OpenAPI info, JWT security definition, enable only in Development
- [x] 2.5 Map Swagger UI middleware: `app.UseSwagger()` + `app.UseSwaggerUI()`

## 3. Error Handling Middleware

- [ ] 3.1 Create `Services/Middleware/ExceptionMiddleware.cs` — catch all exceptions, return Problem Details JSON
- [ ] 3.2 Map specific exception types: `ArgumentException`/validation → 400, `KeyNotFoundException` → 404, other → 500
- [ ] 3.3 Log each exception via Serilog with request path and exception details
- [ ] 3.4 Register `ExceptionMiddleware` in `Program.cs` pipeline (early, before other middleware)

## 4. Data Export/Import

- [ ] 4.1 Create `Services/Export/ExportService.cs` — fetch entity types, entities, relationships, rules from Neo4j
- [ ] 4.2 Create `Services/Import/ImportService.cs` — accept JSON arrays, create/merge into Neo4j (skip duplicates)
- [ ] 4.3 Add `GET /api/export/entity-types` endpoint
- [ ] 4.4 Add `GET /api/export/entities` endpoint
- [ ] 4.5 Add `GET /api/export/relationships` endpoint
- [ ] 4.6 Add `GET /api/export/rules` endpoint
- [ ] 4.7 Add `POST /api/import/entity-types` endpoint
- [ ] 4.8 Add `POST /api/import/entities` endpoint
- [ ] 4.9 Add `POST /api/import/relationships` endpoint
- [ ] 4.10 Add `POST /api/import/rules` endpoint

## 5. Rule Recommendation Engine

- [ ] 5.1 Create `Services/Recommendation/RuleRecommendationService.cs` — collect ontology context, call LLM, parse suggestions
- [ ] 5.2 Create `Models/RecommendedRule.cs` record with `name`, `description`, `condition`, `action`, `priority`, `explanation`
- [ ] 5.3 Add `POST /api/rules/recommend` endpoint accepting optional `hint` string
- [ ] 5.4 Build LLM prompt template that includes entity types, relationships, existing rules, and optional hint
- [ ] 5.5 Parse LLM response into `List<RecommendedRule>` with JSON parsing + fallback handling

## 6. Unit Tests

- [x] 6.1 Add `NSubstitute` NuGet package to test project
- [x] 6.2 Write unit tests for `ExportService` (mock Neo4j repositories)
- [x] 6.3 Write unit tests for `ImportService` (mock Neo4j repositories)
- [x] 6.4 Write unit tests for `RuleRecommendationService` (mock ILlmService)
- [x] 6.5 Write unit tests for `ExceptionMiddleware` (mock HttpContext)
- [x] 6.6 Write unit tests for `ApiKeyAuthenticationHandler` (valid/invalid keys)

## 7. Build & Test

- [x] 7.1 Run `dotnet build` — 0 errors
- [x] 7.2 Run full test suite — 49 passed, 1 skipped (pre-existing)
