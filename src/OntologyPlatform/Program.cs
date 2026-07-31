using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using OntologyPlatform;
using OntologyPlatform.Models;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services;
using OntologyPlatform.Services.Callback;
using OntologyPlatform.Services.Caching;
using OntologyPlatform.Services.Prompts;
using OntologyPlatform.Services.ContextRetrieval;
using OntologyPlatform.Services.LLM;
using OntologyPlatform.Services.Reasoning;
using OntologyPlatform.Services.SemiAutoBuilder;
using OntologyPlatform.MCP;
using OntologyPlatform.SchemaScanner;
using OntologyPlatform.Services.Events;
using Serilog;
using Prometheus;
using OpenTelemetry;
using OpenTelemetry.Trace;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using OntologyPlatform.Services.Auth;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(new Serilog.Formatting.Json.JsonFormatter())
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddOpenTelemetry()
    .WithTracing(tracing =>
    {
        tracing.AddAspNetCoreInstrumentation()
               .AddHttpClientInstrumentation();
        var otlpEndpoint = Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");
        if (!string.IsNullOrEmpty(otlpEndpoint))
            tracing.AddOtlpExporter();
    });

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    o.SerializerOptions.TypeInfoResolver = JsonTypeInfoResolver.Combine(
        AppJsonSerializerContext.Default,
        new DefaultJsonTypeInfoResolver());
});

var config = new OntologyConfig();
builder.Configuration.GetSection("Ontology").Bind(config);

builder.Services.AddSingleton(config);
builder.Services.AddSingleton(config.Neo4j);
builder.Services.AddSingleton(config.Llm);
builder.Services.AddSingleton(config.Embedding);
builder.Services.AddSingleton(config.Audit);
builder.Services.AddSingleton(config.Ontology);
builder.Services.AddSingleton(config.Callbacks);

builder.Services.Configure<DataSourcesConfig>(builder.Configuration.GetSection("Ontology:DataSources"));
builder.Services.AddSingleton(config.McpEvents);
builder.Services.AddSingleton<Microsoft.Extensions.Options.IOptions<McpEventsConfig>>(
    sp => Microsoft.Extensions.Options.Options.Create(config.McpEvents));
builder.Services.AddSingleton(config.Prompts);
builder.Services.AddSingleton(config.ModelRouter);
builder.Services.AddSingleton(config.SemanticCache);
builder.Services.AddSingleton(config.ReasoningDepth);
builder.Services.AddSingleton<DomainEventBus>();

builder.Services.AddSingleton<Neo4jService>();
builder.Services.AddSingleton<NotificationService>();
builder.Services.AddSingleton<AuditService>();
builder.Services.AddSingleton<ConsistencyChecker>();
builder.Services.AddSingleton<VersionService>();

builder.Services.AddSingleton<EntityTypeRepository>();
builder.Services.AddSingleton<RelationshipRepository>();
builder.Services.AddSingleton<InstanceRepository>();
builder.Services.AddSingleton<RuleRepository>();
builder.Services.AddSingleton<ActionRepository>();

builder.Services.AddHttpClient<CallbackDispatcher>();
builder.Services.AddSingleton<CallbackTargetService>();
builder.Services.AddHttpClient("LlmChat", (sp, client) =>
{
    var llmConfig = sp.GetRequiredService<LlmConfig>();
    var endpoint = llmConfig.Endpoint.TrimEnd('/') + "/";
    client.BaseAddress = new Uri(endpoint);
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {llmConfig.ApiKey}");
    client.Timeout = TimeSpan.FromMinutes(10);
});
builder.Services.AddHttpClient("LlmEmbedding", (sp, client) =>
{
    var embeddingConfig = sp.GetRequiredService<EmbeddingConfig>();
    var embedEndpoint = embeddingConfig.Endpoint.TrimEnd('/') + "/";
    client.BaseAddress = new Uri(embedEndpoint);
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {embeddingConfig.ApiKey}");
    client.Timeout = TimeSpan.FromMinutes(10);
});
builder.Services.AddSingleton<ILlmService, OpenAiLlmService>();

builder.Services.AddSingleton<ContextRetrievalService>();
builder.Services.AddSingleton<ReasoningService>();
builder.Services.AddSingleton<SemiAutoBuilderService>();
builder.Services.AddSingleton<OntologyPlatform.Services.Versioning.VersionDiffService>();
builder.Services.AddSingleton<OntologyPlatform.Services.Reasoning.BatchReasoningService>();
builder.Services.AddSingleton<OntologyPlatform.Services.Trace.TraceService>();
builder.Services.AddSingleton<OntologyPlatform.Services.Export.ExportService>();
builder.Services.AddSingleton<OntologyPlatform.Services.Import.ImportService>();
builder.Services.AddSingleton<OntologyPlatform.Services.Recommendation.RuleRecommendationService>();
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<OntologyConfig>>();
    var logger = sp.GetRequiredService<ILogger<PromptTemplateService>>();
    return new PromptTemplateService(config.Value.Prompts.TemplateDirectory, logger);
});
builder.Services.AddSingleton<ModelRouter>();
builder.Services.AddSingleton<SemanticCacheService>();
builder.Services.AddSingleton<DepthProfileResolver>();
builder.Services.AddSingleton<LiveQueryExecutor>();
builder.Services.AddHostedService<CacheCleanupWorker>();
builder.Services.AddSingleton<McpToolService>();
builder.Services.AddSingleton<ScanResultStore>();

builder.Services.AddSingleton<ISchemaScanner, PostgresSchemaScanner>();
builder.Services.AddSingleton<ISchemaScanner, MySqlSchemaScanner>();
builder.Services.AddSingleton<ISchemaScanner, SqlServerSchemaScanner>();
builder.Services.AddSingleton<ISchemaScanner, MongoSchemaScanner>();
builder.Services.AddSingleton<ISchemaScanner, SqliteSchemaScanner>();
builder.Services.AddSingleton<SchemaScannerRegistry>();
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<DataSourcesConfig>>();
    var pluginDir = config.Value.PluginDirectory ?? "./scanner-plugins";
    var logger = sp.GetRequiredService<ILogger<ScannerPluginLoader>>();
    var registry = sp.GetRequiredService<SchemaScannerRegistry>();
    var loader = new ScannerPluginLoader(pluginDir, logger, registry);
    loader.LoadPlugins();
    return loader;
});
builder.Services.AddHostedService<DriftDetectionWorker>();

var jwtConfig = new JwtConfig();
builder.Configuration.GetSection("Jwt").Bind(jwtConfig);
builder.Services.AddSingleton(jwtConfig);

var apiKeyConfig = new ApiKeyConfig { Keys = builder.Configuration.GetSection("ApiKeys").Get<List<string>>() ?? [] };
builder.Services.AddSingleton(apiKeyConfig);
builder.Services.AddSingleton<UserStore>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = "Combined";
    options.DefaultChallengeScheme = "Combined";
})
.AddPolicyScheme("Combined", "Combined", options =>
{
    options.ForwardDefaultSelector = ctx =>
    {
        if (ctx.Request.Headers.ContainsKey("X-Api-Key"))
            return ApiKeyAuthenticationOptions.DefaultScheme;
        return JwtBearerDefaults.AuthenticationScheme;
    };
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtConfig.Issuer,
        ValidAudience = jwtConfig.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtConfig.Secret))
    };
})
.AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
    ApiKeyAuthenticationOptions.DefaultScheme, null);

builder.Services.AddAuthorization();

builder.Services.AddOpenApi();

builder.Services.AddHealthChecks()
    .AddCheck<OntologyPlatform.Services.Health.Neo4jHealthCheck>("neo4j")
    .AddCheck<OntologyPlatform.Services.Health.LlmHealthCheck>("llm")
    .AddCheck<OntologyPlatform.Services.Health.AuditStorageHealthCheck>("auditStorage");

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<McpToolService>();

var app = builder.Build();

var pathBase = app.Configuration.GetValue<string>("PathBase");
if (!string.IsNullOrEmpty(pathBase))
{
    app.UsePathBase(pathBase);
}

app.MapGet("/__probe__", (HttpContext ctx) => Results.Ok(new
{
    ConfigPathBase = pathBase,
    ReqPathBase = ctx.Request.PathBase.Value,
    ReqPath = ctx.Request.Path.Value,
    Env = app.Environment.EnvironmentName,
    ASPNETCORE_ENV = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
    ContentRoot = app.Environment.ContentRootPath
})).AllowAnonymous();

app.MapOpenApi();

app.UseMiddleware<OntologyPlatform.Services.Middleware.ExceptionMiddleware>();

app.UseStaticFiles();
app.UseHttpMetrics();
app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api").RequireAuthorization();

api.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = async (ctx, report) =>
    {
        ctx.Response.ContentType = "application/json";
        var result = new HealthCheckResponse
        {
            Status = report.Status.ToString(),
            Components = report.Entries.ToDictionary(
                e => e.Key,
                e => new HealthComponent { Status = e.Value.Status.ToString(), Description = e.Value.Description ?? e.Value.Exception?.Message }
            ),
            Timestamp = DateTime.UtcNow
        };
        await System.Text.Json.JsonSerializer.SerializeAsync(ctx.Response.Body, result, AppJsonSerializerContext.Default.HealthCheckResponse);
    }
}).AllowAnonymous();

app.MapMetrics();

var authApi = app.MapGroup("/api/auth").AllowAnonymous();

authApi.MapPost("/login", (UserStore users, JwtConfig config, LoginRequest req) =>
{
    if (!users.Validate(req.Username, req.Password))
        return Results.Unauthorized();

    var tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
    var key = Encoding.UTF8.GetBytes(config.Secret);
    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity([new Claim(ClaimTypes.Name, req.Username)]),
        Expires = DateTime.UtcNow.AddHours(24),
        Issuer = config.Issuer,
        Audience = config.Audience,
        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
    };
    var token = tokenHandler.CreateToken(tokenDescriptor);
    return Results.Ok(new LoginResponse { Token = tokenHandler.WriteToken(token) });
});

authApi.MapPut("/password", (UserStore users, HttpContext ctx, ChangePasswordRequest req) =>
{
    var username = ctx.User.Identity?.Name;
    if (string.IsNullOrEmpty(username))
        return Results.Unauthorized();
    if (!users.ChangePassword(username, req.OldPassword, req.NewPassword))
        return Results.BadRequest(new McpError { Code = "INVALID_PASSWORD", Message = "Old password is incorrect" });
    return Results.Ok(new { message = "Password changed successfully" });
});

api.MapGet("/entity-types", async (EntityTypeRepository repo, string? filter, string? group) =>
    await repo.GetAllAsync(filter, group));

api.MapGet("/entity-types/{name}", async (EntityTypeRepository repo, string name) =>
{
    var result = await repo.GetByNameAsync(name);
    return result is not null ? Results.Ok(result) : Results.NotFound();
});

api.MapPost("/entity-types", async (EntityTypeRepository repo, ConsistencyChecker checker, EntityType entity) =>
{
    entity.CreatedAt = DateTime.UtcNow;
    entity.UpdatedAt = DateTime.UtcNow;
    await repo.CreateAsync(entity);
    await checker.AssertNoViolationsAsync();
    _ = checker.CheckSemanticContradictionsAsync(changedEntity: entity.Name);
    return Results.Created($"/api/entity-types/{entity.Name}", entity);
});

api.MapPut("/entity-types/{name}", async (EntityTypeRepository repo, ConsistencyChecker checker, string name, EntityType entity) =>
{
    entity.UpdatedAt = DateTime.UtcNow;
    await repo.UpdateAsync(name, entity);
    await checker.AssertNoViolationsAsync();
    _ = checker.CheckSemanticContradictionsAsync(changedEntity: entity.Name);
    return Results.Ok(entity);
});

api.MapDelete("/entity-types/{name}", async (EntityTypeRepository repo, string name) =>
{
    await repo.SoftDeleteAsync(name);
    return Results.NoContent();
});

api.MapGet("/relationships", async (RelationshipRepository repo, string? filter, string? group) =>
    await repo.GetAllAsync(filter, group));

api.MapGet("/relationships/{name}", async (RelationshipRepository repo, string name) =>
{
    var result = await repo.GetByNameAsync(name);
    return result is not null ? Results.Ok(result) : Results.NotFound();
});

api.MapPost("/relationships", async (RelationshipRepository repo, ConsistencyChecker checker, OntologyPlatform.Models.Relationship relationship) =>
{
    relationship.CreatedAt = DateTime.UtcNow;
    await repo.CreateAsync(relationship);
    await checker.AssertNoViolationsAsync();
    return Results.Created($"/api/relationships/{relationship.Name}", relationship);
});

api.MapPut("/relationships/{name}", async (RelationshipRepository repo, ConsistencyChecker checker, string name, OntologyPlatform.Models.Relationship relationship) =>
{
    await repo.UpdateAsync(name, relationship);
    await checker.AssertNoViolationsAsync();
    return Results.Ok(relationship);
});

api.MapDelete("/relationships/{name}", async (RelationshipRepository repo, string name) =>
{
    await repo.DeleteAsync(name);
    return Results.NoContent();
});

api.MapGet("/rules", async (RuleRepository repo, string? entity) =>
    await repo.GetAllAsync(entity));

api.MapGet("/rules/{name}", async (RuleRepository repo, string name) =>
{
    var result = await repo.GetByNameAsync(name);
    return result is not null ? Results.Ok(result) : Results.NotFound();
});

api.MapPost("/rules", async (RuleRepository repo, ConsistencyChecker checker, BusinessRule rule) =>
{
    rule.CreatedAt = DateTime.UtcNow;
    rule.UpdatedAt = DateTime.UtcNow;
    await repo.CreateAsync(rule);
    await checker.AssertNoViolationsAsync();
    _ = checker.CheckSemanticContradictionsAsync(changedRule: rule.Name);
    return Results.Created($"/api/rules/{rule.Name}", rule);
});

api.MapPut("/rules/{name}", async (RuleRepository repo, ConsistencyChecker checker, string name, BusinessRule rule) =>
{
    rule.UpdatedAt = DateTime.UtcNow;
    await repo.UpdateAsync(name, rule);
    await checker.AssertNoViolationsAsync();
    _ = checker.CheckSemanticContradictionsAsync(changedRule: rule.Name);
    return Results.Ok(rule);
});

api.MapDelete("/rules/{name}", async (RuleRepository repo, string name) =>
{
    await repo.DeleteAsync(name);
    return Results.NoContent();
});

api.MapGet("/instances/{type}", async (InstanceRepository repo, string type) =>
    await repo.GetAllAsync(type));

api.MapGet("/instances/{type}/{id}", async (InstanceRepository repo, string type, string id) =>
{
    var result = await repo.GetByIdAsync(type, id);
    return result is not null ? Results.Ok(result) : Results.NotFound();
});

api.MapPost("/instances/{type}", async (InstanceRepository repo, string type, Dictionary<string, object?> properties) =>
{
    await repo.CreateAsync(type, properties);
    return Results.Created($"/api/instances/{type}/{properties.GetValueOrDefault("id")}", properties);
});

api.MapGet("/actions", async (ActionRepository repo, string? filter) =>
    await repo.GetAllAsync(filter));

api.MapGet("/actions/{name}", async (ActionRepository repo, string name) =>
{
    var result = await repo.GetByNameAsync(name);
    return result is not null ? Results.Ok(result) : Results.NotFound();
});

api.MapPost("/actions", async (ActionRepository repo, BusinessAction action) =>
{
    action.CreatedAt = DateTime.UtcNow;
    await repo.CreateAsync(action);
    return Results.Created($"/api/actions/{action.Name}", action);
});

api.MapPut("/actions/{name}", async (ActionRepository repo, string name, BusinessAction action) =>
{
    await repo.UpdateAsync(name, action);
    return Results.Ok(action);
});

api.MapDelete("/actions/{name}", async (ActionRepository repo, string name) =>
{
    await repo.SoftDeleteAsync(name);
    return Results.NoContent();
});

api.MapGet("/export/entity-types", async (OntologyPlatform.Services.Export.ExportService svc) =>
    Results.Ok(await svc.ExportEntityTypesAsync()));

api.MapGet("/export/entities", async (OntologyPlatform.Services.Export.ExportService svc) =>
    Results.Ok(await svc.ExportEntitiesAsync()));

api.MapGet("/export/relationships", async (OntologyPlatform.Services.Export.ExportService svc) =>
    Results.Ok(await svc.ExportRelationshipsAsync()));

api.MapGet("/export/rules", async (OntologyPlatform.Services.Export.ExportService svc) =>
    Results.Ok(await svc.ExportRulesAsync()));

api.MapPost("/import/entity-types", async (OntologyPlatform.Services.Import.ImportService svc, List<EntityType> items) =>
    Results.Created("", await svc.ImportEntityTypesAsync(items)));

api.MapPost("/import/entities", async (OntologyPlatform.Services.Import.ImportService svc, List<Dictionary<string, object?>> items) =>
{
    var types = items.Select(i => i.GetValueOrDefault("_type")?.ToString()).Where(t => t != null).Distinct().ToList();
    int totalCreated = 0, totalSkipped = 0;
    foreach (var type in types)
    {
        var typedItems = items.Where(i => i.GetValueOrDefault("_type")?.ToString() == type).ToList();
        var result = await svc.ImportEntitiesAsync(type!, typedItems);
        totalCreated += result.Created;
        totalSkipped += result.Skipped;
    }
    return Results.Created("", new ImportSummaryResponse { Created = totalCreated, Skipped = totalSkipped });
});

api.MapPost("/import/relationships", async (OntologyPlatform.Services.Import.ImportService svc, List<Relationship> items) =>
    Results.Created("", await svc.ImportRelationshipsAsync(items)));

api.MapPost("/import/rules", async (OntologyPlatform.Services.Import.ImportService svc, List<BusinessRule> items) =>
    Results.Created("", await svc.ImportRulesAsync(items)));

api.MapPost("/rules/recommend", async (OntologyPlatform.Services.Recommendation.RuleRecommendationService svc, RecommendRequest req) =>
    Results.Ok(await svc.RecommendAsync(req.Hint)));

api.MapPost("/chat/graph", async (EntityTypeRepository entityRepo, RelationshipRepository relationshipRepo, OntologyPlatform.Repositories.RuleRepository ruleRepo, ILlmService llm, GraphChatRequest req) =>
{
    var entities = await entityRepo.GetAllAsync();
    var relationships = await relationshipRepo.GetAllAsync();
    var rules = await ruleRepo.GetAllAsync();

    var ontologyContext = JsonSerializer.Serialize(new { entities, relationships, rules }, AppJsonSerializerContext.Default.OntologyContext);
    var systemPrompt = """
You are an ontology editor. The user wants to modify the ontology graph via natural language.
Current ontology context:
""" + ontologyContext + """

Respond with a JSON array of operations. Each operation has:
- "operation": one of "create_entity", "update_entity", "delete_entity", "create_relationship", "delete_relationship", "create_rule", "update_rule", "delete_rule"
- "entity": entity object (for create/update_entity) with fields: name, description, domain, attributes (array of {name, data_type, required}), parent_entity_type
- "entity_name": name of the entity to delete/update
- "relationship": relationship object (for create_relationship) with fields: name, description, source_entity_type, target_entity_type, source_label, target_label
- "relationship_name": name of the relationship to delete
- "rule": rule object (for create_rule) with fields: name, condition_nl, action_nl, applies_to_entity_types, priority, state
- "rule_name": name of the rule to delete/update

Only return the JSON array, no other text.
""";

    try
    {
        var operations = await llm.ChatStructuredAsync<List<GraphEditOperation>>(systemPrompt, req.Message);
        var applied = new List<string>();
        var errors = new List<string>();

        foreach (var op in operations ?? [])
        {
            try
            {
                switch (op.Operation)
                {
                    case "create_entity" when op.Entity != null:
                        op.Entity.CreatedAt = DateTime.UtcNow;
                        op.Entity.UpdatedAt = DateTime.UtcNow;
                        await entityRepo.CreateAsync(op.Entity);
                        applied.Add($"Created entity '{op.Entity.Name}'");
                        break;
                    case "update_entity" when op.EntityName != null && op.Entity != null:
                        op.Entity.UpdatedAt = DateTime.UtcNow;
                        await entityRepo.UpdateAsync(op.EntityName, op.Entity);
                        applied.Add($"Updated entity '{op.EntityName}'");
                        break;
                    case "delete_entity" when op.EntityName != null:
                        await entityRepo.SoftDeleteAsync(op.EntityName);
                        applied.Add($"Deleted entity '{op.EntityName}'");
                        break;
                    case "create_relationship" when op.Relationship != null:
                        op.Relationship.CreatedAt = DateTime.UtcNow;
                        await relationshipRepo.CreateAsync(op.Relationship);
                        applied.Add($"Created relationship '{op.Relationship.Name}'");
                        break;
                    case "delete_relationship" when op.RelationshipName != null:
                        await relationshipRepo.DeleteAsync(op.RelationshipName);
                        applied.Add($"Deleted relationship '{op.RelationshipName}'");
                        break;
                    case "create_rule" when op.Rule != null:
                        op.Rule.CreatedAt = DateTime.UtcNow;
                        await ruleRepo.CreateAsync(op.Rule);
                        applied.Add($"Created rule '{op.Rule.Name}'");
                        break;
                    case "update_rule" when op.RuleName != null && op.Rule != null:
                        op.Rule.UpdatedAt = DateTime.UtcNow;
                        await ruleRepo.UpdateAsync(op.RuleName, op.Rule);
                        applied.Add($"Updated rule '{op.RuleName}'");
                        break;
                    case "delete_rule" when op.RuleName != null:
                        await ruleRepo.DeleteAsync(op.RuleName);
                        applied.Add($"Deleted rule '{op.RuleName}'");
                        break;
                    default:
                        errors.Add($"Unknown operation: {op.Operation}");
                        break;
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Error executing {op.Operation}: {ex.Message}");
            }
        }

        var reply = applied.Count > 0
            ? $"Done: {string.Join(", ", applied)}" + (errors.Count > 0 ? $"\nErrors: {string.Join(", ", errors)}" : "")
            : "I couldn't determine what changes to make. Please be more specific.";

        return Results.Ok(new GraphChatResponse { Reply = reply, Applied = applied, Errors = errors });
    }
    catch (Exception ex)
    {
        return Results.Ok(new GraphChatResponse { Reply = $"Error processing request: {ex.Message}", Errors = [ex.Message] });
    }
});

api.MapGet("/reason/stream", async (ReasoningService reasoner, ContextRetrievalService contextRetrieval, ILlmService llm, HttpContext ctx, CancellationToken ct) =>
{
    var question = ctx.Request.Query["question"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(question))
        return Results.BadRequest(new McpError { Code = "INVALID_ARGUMENT", Message = "question parameter is required" });

    ctx.Response.ContentType = "text/event-stream";
    ctx.Response.Headers.CacheControl = "no-cache";
    ctx.Response.Headers.Connection = "keep-alive";

    try
    {
        var systemPrompt = "You are a business ontology reasoning assistant. Analyze the question using the provided context and produce a clear conclusion.";
        var context = await contextRetrieval.RetrieveContextAsync(question);
        var contextStr = System.Text.Json.JsonSerializer.Serialize(context, AppJsonSerializerContext.Default.OntologyContext);
        var userMessage = $"Question: {question}\n\nOntology Context:\n{contextStr}";

        await foreach (var token in llm.ChatStreamingAsync(systemPrompt, userMessage, ct: ct))
        {
            var payload = System.Text.Json.JsonSerializer.Serialize(new SseTokenEvent { Content = token }, AppJsonSerializerContext.Default.SseTokenEvent);
            await ctx.Response.WriteAsync($"data: {payload}\n\n", ct);
            await ctx.Response.Body.FlushAsync(ct);
        }

        var meta = System.Text.Json.JsonSerializer.Serialize(new SseMetaEvent { Confidence = 0.85, ConfidenceLevel = "medium" }, AppJsonSerializerContext.Default.SseMetaEvent);
        await ctx.Response.WriteAsync($"data: {meta}\n\n", ct);
        await ctx.Response.Body.FlushAsync(ct);

        var done = System.Text.Json.JsonSerializer.Serialize(new SseDoneEvent(), AppJsonSerializerContext.Default.SseDoneEvent);
        await ctx.Response.WriteAsync($"data: {done}\n\n", ct);
        await ctx.Response.Body.FlushAsync(ct);
    }
    catch (OperationCanceledException) { }
    catch (Exception ex)
    {
        var err = System.Text.Json.JsonSerializer.Serialize(new SseErrorEvent { Message = ex.Message }, AppJsonSerializerContext.Default.SseErrorEvent);
        await ctx.Response.WriteAsync($"data: {err}\n\n", CancellationToken.None);
        await ctx.Response.Body.FlushAsync(CancellationToken.None);
    }

    return Results.Empty;
});

api.MapPost("/reason", async (ReasoningService reasoner, AuditService audit, CallbackDispatcher callback, ReasoningRequest req) =>
{
    var depth = req.Depth;
    if (depth != null && depth != "fast" && depth != "standard" && depth != "deep")
        return Results.BadRequest(new McpError { Code = "INVALID_ARGUMENT", Message = $"Invalid depth '{depth}'. Must be 'fast', 'standard', or 'deep'." });

    if (req.LiveQueries != null && req.LiveQueries.Any(q => string.IsNullOrEmpty(q.DatasourceId) || string.IsNullOrEmpty(q.QueryName)))
        return Results.BadRequest(new McpError { Code = "INVALID_ARGUMENT", Message = "Each live_query must have datasource_id and query_name." });

    var decision = await reasoner.ReasonAsync(req.Question, req.EntityIds, depth, req.LiveQueries, req.TemplateName, req.CacheBypass);
    decision.AgentId = req.AgentId;

    var callbackResults = await callback.DispatchAsync(decision);
    decision.CallbackStatus = callbackResults.Count == 0
        ? "none"
        : (callbackResults.All(r => r.Success) ? "dispatched" : "partial_failure");

    await audit.RecordAsync(new AuditRecord
    {
        DecisionId = decision.DecisionId,
        Timestamp = decision.Timestamp,
        AgentId = decision.AgentId,
        Question = decision.Question,
        ReasoningChain = string.Join("\n", decision.ReasoningChain),
        Confidence = decision.Confidence,
        ConfidenceDetail = decision.ConfidenceDetail,
        FinalConclusion = decision.Conclusion,
        Actions = decision.Actions,
        ContextUsed = req.Context?.ToString(),
        InputData = decision.InputData?.ToString(),
        RawLlmOutput = decision.RawLlmOutput,
        CallbackStatus = decision.CallbackStatus
    });

    return Results.Ok(new ReasoningResponse
    {
        DecisionId = decision.DecisionId,
        Conclusion = decision.Conclusion,
        ReasoningChain = decision.ReasoningChain,
        Confidence = decision.Confidence,
        ConfidenceLevel = decision.ConfidenceLevel,
        ConfidenceDetail = decision.ConfidenceDetail,
        Actions = decision.Actions,
        AgentId = decision.AgentId,
        Timestamp = decision.Timestamp,
        Question = decision.Question,
        CallbackStatus = decision.CallbackStatus,
        CallbackTargets = callbackResults
    });
});

api.MapGet("/callbacks", (CallbackTargetService svc) =>
    Results.Ok(svc.List()));

api.MapPost("/callbacks", (CallbackTargetService svc, CallbackTarget target) =>
{
    try
    {
        var registered = svc.Register(target);
        return Results.Created($"/api/callbacks/{registered.Id}", registered);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new McpError { Message = ex.Message });
    }
});

api.MapDelete("/callbacks/{id}", (CallbackTargetService svc, string id) =>
    svc.Remove(id) ? Results.NoContent() : Results.NotFound());

api.MapPost("/feedback", async (AuditService audit, InstanceRepository instances, FeedbackRequest feedback) =>
{
    var original = await audit.GetByDecisionIdAsync(feedback.ExecutionId);
    if (original == null)
        return Results.NotFound(new McpError { Message = $"No decision found for execution_id '{feedback.ExecutionId}'" });

    await audit.RecordFeedbackAsync(new FeedbackRecord
    {
        ExecutionId = feedback.ExecutionId,
        Status = feedback.Status,
        Result = feedback.Result,
        Timestamp = DateTime.UtcNow
    });

    var instanceUpdates = new List<string>();
    if (feedback.Status.Equals("success", StringComparison.OrdinalIgnoreCase) && feedback.Result != null)
    {
        foreach (var kvp in feedback.Result)
        {
            if (kvp.Key.Contains('/') && kvp.Value is { } entityRef)
            {
                var parts = kvp.Key.Split('/');
                if (parts.Length == 2)
                {
                    var updated = new Dictionary<string, object?>
                    {
                        ["id"] = parts[1],
                        ["status"] = feedback.Status,
                        ["updated_at"] = DateTime.UtcNow
                    };
                    if (entityRef is System.Text.Json.Nodes.JsonObject jo)
                    {
                        foreach (var prop in jo)
                            updated[prop.Key] = prop.Value != null ? System.Text.Json.JsonSerializer.SerializeToNode(prop.Value) : null;
                    }
                    await instances.UpdateAsync(parts[0], parts[1], updated);
                    instanceUpdates.Add(kvp.Key);
                }
            }
        }
    }

    return Results.Ok(new FeedbackResponse
    {
        ExecutionId = feedback.ExecutionId,
        InstancesUpdated = instanceUpdates
    });
});

api.MapGet("/audit/{decisionId}", async (AuditService audit, string decisionId) =>
{
    var record = await audit.GetByDecisionIdAsync(decisionId);
    return record is not null ? Results.Ok(record) : Results.NotFound();
});

api.MapGet("/notifications", async (NotificationService ns) =>
    await ns.GetAllAsync());

api.MapPost("/notifications/{id}/read", async (NotificationService ns, string id) =>
{
    await ns.MarkAsReadAsync(id);
    return Results.Ok();
});

api.MapGet("/versions", async (VersionService vs) =>
    await vs.GetAllVersionsAsync());

api.MapPost("/versions", async (VersionService vs, CreateVersionRequest req) =>
{
    var version = await vs.CreateSnapshotAsync(req.Description);
    return Results.Created($"/api/versions/{version.VersionTag}", version);
});

api.MapPost("/versions/{tag}/rollback", async (VersionService vs, string tag) =>
{
    await vs.RollbackAsync(tag);
    return Results.Ok(new RollbackResponse { Version = tag });
});

api.MapPost("/suggestions/entities", async (SemiAutoBuilderService builder, List<TableSchema> tables) =>
    await builder.SuggestEntitiesAsync(tables));

api.MapPost("/suggestions/relationships", async (SemiAutoBuilderService builder, RelationshipSuggestionRequest req) =>
    await builder.SuggestRelationshipsAsync(req.Tables, req.Entities));

api.MapGet("/datasources", (SchemaScannerRegistry registry) =>
    Results.Ok(registry.ListDataSources()));

api.MapGet("/datasources/{id}", (SchemaScannerRegistry registry, string id) =>
{
    var source = registry.GetDataSource(id);
    return source is not null ? Results.Ok(source) : Results.NotFound();
});

api.MapGet("/datasources/providers", (SchemaScannerRegistry registry) =>
    Results.Ok(registry.SupportedProviders));

api.MapGet("/datasources/groups", (SchemaScannerRegistry registry) =>
    Results.Ok(registry.ListDataSources().Select(s => s.Group).Where(g => !string.IsNullOrEmpty(g)).Distinct().OrderBy(g => g).ToList()));

api.MapPost("/datasources", (SchemaScannerRegistry registry, DataSourceConfig source) =>
{
    try
    {
        var registered = registry.RegisterDataSource(source);
        return Results.Created($"/api/datasources/{registered.Id}", registered);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new McpError { Message = ex.Message });
    }
});

api.MapDelete("/datasources/{id}", (SchemaScannerRegistry registry, string id) =>
    registry.RemoveDataSource(id) ? Results.NoContent() : Results.NotFound());

api.MapPut("/datasources/{id}", (SchemaScannerRegistry registry, string id, DataSourceConfig source) =>
{
    var existing = registry.GetDataSource(id);
    if (existing == null) return Results.NotFound();
    source.Id = id;
    try { return Results.Ok(registry.RegisterDataSource(source)); }
    catch (ArgumentException ex) { return Results.BadRequest(new McpError { Message = ex.Message }); }
});

api.MapGet("/datasources/{id}/test", async (SchemaScannerRegistry registry, string id) =>
{
    var source = registry.GetDataSource(id);
    if (source == null) return Results.NotFound();
    var scanner = registry.GetScanner(source.Provider);
    var ok = await scanner.TestConnectionAsync(source);
    return Results.Ok(new DatasourceTestResponse { Connected = ok });
});

api.MapPost("/datasources/{id}/scan", async (SchemaScannerRegistry registry, ScanResultStore scanStore, string id) =>
{
    var source = registry.GetDataSource(id);
    if (source == null) return Results.NotFound();

    var tables = await registry.ScanWithFiltersAsync(source);
    var views = source.ScanViews ? await registry.ScanViewsWithFiltersAsync(source) : [];
    var procedures = source.ScanProcedures ? await registry.ScanProceduresWithFiltersAsync(source) : [];
    var queryTables = await registry.ScanCustomQueriesAsync(source);

    source.LastScanAt = DateTime.UtcNow;

    scanStore.Store(source.Id, new ScanData
    {
        Tables = tables,
        Views = views,
        Procedures = procedures,
        CustomQueries = queryTables
    });

    return Results.Ok(new ScanResponse
    {
        DataSource = source.Name,
        ScannedTables = tables.Count + queryTables.Count,
        ScannedViews = views.Count,
        ScannedProcedures = procedures.Count
    });
});

api.MapPost("/datasources/{id}/suggest", async (SchemaScannerRegistry registry, SemiAutoBuilderService builder, ScanResultStore scanStore, string id) =>
{
    var source = registry.GetDataSource(id);
    if (source == null) return Results.NotFound();

    var scanData = scanStore.Get(id);
    if (scanData == null)
        return Results.BadRequest(new McpError { Code = "NO_SCAN_DATA", Message = "No scan data found. Run a scan first." });

    var allTables = scanData.Tables.Concat(scanData.CustomQueries).ToList();
    var entities = await builder.SuggestEntitiesAsync(allTables, scanData.Views, scanData.Procedures);
    var relationships = await builder.SuggestRelationshipsAsync(allTables, entities);

    scanStore.StoreSuggest(source.Id, new SuggestData { Entities = entities, Relationships = relationships });

    return Results.Ok(new SuggestResponse
    {
        DataSource = source.Name,
        Entities = entities,
        Relationships = relationships
    });
});

api.MapPost("/datasources/{id}/suggest/apply", async (SchemaScannerRegistry registry, ScanResultStore scanStore, EntityTypeRepository entityRepo, RelationshipRepository relationshipRepo, string id, string? mode) =>
{
    var source = registry.GetDataSource(id);
    if (source == null) return Results.NotFound();

    var suggestData = scanStore.GetSuggest(id);
    if (suggestData?.Entities == null && suggestData?.Relationships == null)
        return Results.BadRequest(new McpError { Code = "NO_SUGGEST_DATA", Message = "No suggestion data found. Run suggest first." });

    // replace mode: delete existing entities/relationships with same group
    if (mode == "replace" && !string.IsNullOrEmpty(source.Group))
    {
        await entityRepo.DeleteByGroupAsync(source.Group);
        await relationshipRepo.DeleteByGroupAsync(source.Group);
    }

    var created = new List<string>();
    foreach (var suggestion in suggestData.Entities ?? [])
    {
        var entity = new EntityType
        {
            Name = suggestion.Name,
            Description = suggestion.Description,
            Attributes = suggestion.Attributes ?? [],
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        await entityRepo.CreateAsync(entity, source.Group);
        created.Add($"entity:{suggestion.Name}");
    }

    foreach (var suggestion in suggestData.Relationships ?? [])
    {
        var rel = new Relationship
        {
            Name = suggestion.Name,
            Description = suggestion.Description,
            SourceEntityType = suggestion.SourceEntity,
            TargetEntityType = suggestion.TargetEntity,
            CreatedAt = DateTime.UtcNow
        };
        await relationshipRepo.CreateAsync(rel, source.Group);
        created.Add($"relationship:{suggestion.Name}");
    }

    return Results.Ok(new ApplySuggestResponse { Applied = created });
});

api.MapPost("/datasources/{id}/scan-raw", async (SchemaScannerRegistry registry, string id) =>
{
    var source = registry.GetDataSource(id);
    if (source == null) return Results.NotFound();
    var tables = await registry.ScanWithFiltersAsync(source);
    source.LastScanAt = DateTime.UtcNow;
    return Results.Ok(tables);
});

api.MapPost("/datasources/{id}/drift", async (SchemaScannerRegistry registry, SemiAutoBuilderService builder, EntityTypeRepository repo, string id) =>
{
    var source = registry.GetDataSource(id);
    if (source == null) return Results.NotFound();
    var tables = await registry.ScanWithFiltersAsync(source);
    var views = source.ScanViews ? await registry.ScanViewsWithFiltersAsync(source) : [];
    var procedures = source.ScanProcedures ? await registry.ScanProceduresWithFiltersAsync(source) : [];
    var ontology = await repo.GetAllAsync();
    var result = await builder.DetectDriftAsync(tables, views, procedures, ontology);
    return Results.Ok(JsonSerializer.Deserialize<DriftResult>(result, AppJsonSerializerContext.Default.DriftResult));
});

api.MapPost("/datasources/plugins/reload", async (ScannerPluginLoader loader, NotificationService notifications) =>
{
    try
    {
        loader.ReloadPlugins();
        await notifications.AddAsync(new Notification
        {
            Severity = "info",
            Category = "plugin",
            Message = "Scanner plugins reloaded successfully",
            CreatedAt = DateTime.UtcNow
        });
        return Results.Ok(new PluginReloadResponse { Status = "ok" });
    }
    catch (Exception ex)
    {
        await notifications.AddAsync(new Notification
        {
            Severity = "warning",
            Category = "plugin",
            Message = $"Plugin reload error: {ex.Message}",
            CreatedAt = DateTime.UtcNow
        });
        return Results.Problem(ex.Message, statusCode: 500);
    }
});

api.MapPost("/datasources/scan-and-suggest", async (SchemaScannerRegistry registry, SemiAutoBuilderService builder, DataSourceConfig source) =>
{
    try
    {
        var scanner = registry.GetScanner(source.Provider);
        var tables = await scanner.ScanAsync(source);
        var entities = await builder.SuggestEntitiesAsync(tables);
        var relationships = await builder.SuggestRelationshipsAsync(tables, entities);
        return Results.Ok(new ScanAndSuggestResponse { Tables = tables, Entities = entities, Relationships = relationships });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new McpError { Message = ex.Message });
    }
});

app.MapMcp("/mcp").RequireAuthorization();

app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }

public record ReasoningRequest
{
    public string Question { get; set; } = string.Empty;
    public List<string>? EntityIds { get; set; }
    public string? AgentId { get; set; }
    public object? Context { get; set; }
    public string? Depth { get; set; }
    public List<LiveQueryDef>? LiveQueries { get; set; }
    public string? TemplateName { get; set; }
    public bool CacheBypass { get; set; }
}

public record CreateVersionRequest
{
    public string Description { get; set; } = string.Empty;
}

public record RelationshipSuggestionRequest
{
    public List<TableSchema> Tables { get; set; } = new();
    public List<EntitySuggestion> Entities { get; set; } = new();
}

public record LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public record ChangePasswordRequest
{
    public string OldPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public record RecommendRequest
{
    public string? Hint { get; set; }
}

public record GraphChatRequest
{
    public string Message { get; set; } = string.Empty;
}

public record GraphEditOperation
{
    public string Operation { get; set; } = string.Empty; // create_entity, update_entity, delete_entity, create_relationship, delete_relationship, create_rule, update_rule, delete_rule
    public EntityType? Entity { get; set; }
    public string? EntityName { get; set; }
    public Relationship? Relationship { get; set; }
    public string? RelationshipName { get; set; }
    public BusinessRule? Rule { get; set; }
    public string? RuleName { get; set; }
}

public record GraphChatResponse
{
    public string Reply { get; set; } = string.Empty;
    public List<string> Applied { get; set; } = [];
    public List<string> Errors { get; set; } = [];
}
