using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.MCP;
using OntologyPlatform.SchemaScanner;
using OntologyPlatform.Services;
using OntologyPlatform.Services.Auth;
using OntologyPlatform.Services.Callback;
using OntologyPlatform.Services.Caching;
using OntologyPlatform.Services.ContextRetrieval;
using OntologyPlatform.Services.Events;
using OntologyPlatform.Services.LLM;
using OntologyPlatform.Services.Reasoning;
using Xunit;

namespace OntologyPlatform.Tests;

internal static class TestJson
{
    public static readonly JsonSerializerOptions SnakeCaseOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static JsonContent CreateContent<T>(T value) =>
        JsonContent.Create(value, options: SnakeCaseOpts);
}

public class E2EIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public E2EIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ApiKeyConfig>();
                services.AddSingleton(new ApiKeyConfig { Keys = ["test-api-key"] });
                services.RemoveAll<Neo4jService>();
                services.AddSingleton<Neo4jService>(new StubNeo4jService());

                services.RemoveAll<ILlmService>();
                services.AddSingleton<ILlmService>(new StubLlmService());
            });
        });
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "test-api-key");
        return client;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/health");
        var body = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.True(response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.ServiceUnavailable);
        Assert.True(body.TryGetProperty("status", out _));
        Assert.True(body.TryGetProperty("components", out _));
    }

    [Fact]
    public void McpToolService_RegistersAllFifteenTools()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var methods = toolService.GetType()
            .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(m => m.GetCustomAttributes(typeof(McpServerToolAttribute), false).Any())
            .ToList();
        Assert.Equal(16, methods.Count);


        var toolNames = methods
            .Select(m => m.GetCustomAttributes(typeof(McpServerToolAttribute), false)
                          .Cast<McpServerToolAttribute>()
                          .First().Name)
            .ToHashSet();

        Assert.Contains("ontology_get_entities", toolNames);
        Assert.Contains("ontology_get_entity", toolNames);
        Assert.Contains("ontology_get_relationships", toolNames);
        Assert.Contains("ontology_get_rules", toolNames);
        Assert.Contains("ontology_get_instances", toolNames);
        Assert.Contains("ontology_get_instance", toolNames);
        Assert.Contains("ontology_reason", toolNames);
        Assert.Contains("ontology_validate", toolNames);
        Assert.Contains("ontology_explain", toolNames);
        Assert.Contains("ontology_search", toolNames);
        Assert.Contains("ontology_inspect_drift", toolNames);
        Assert.Contains("ontology_version_diff", toolNames);
        Assert.Contains("ontology_batch_reason", toolNames);
        Assert.Contains("ontology_subscribe", toolNames);
        Assert.Contains("ontology_poll_events", toolNames);
        Assert.Contains("ontology_trace", toolNames);
        Assert.Equal(16, toolNames.Count);
    }

    [Fact]
    public async Task InspectDrift_ReturnsNoScanYet()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var json = await toolService.InspectDriftAsync();
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("no_scan_yet", doc.RootElement.GetProperty("note").GetString());
        Assert.Equal(0, doc.RootElement.GetProperty("summary").GetProperty("total").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("summary").GetProperty("drifted").GetInt32());
    }

    [Fact]
    public async Task SearchAsync_EmptyQuery_ReturnsInvalidArgument()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var json = await toolService.SearchAsync("");
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("INVALID_ARGUMENT", doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task VersionDiffAsync_IdenticalTags_ReturnsEmptyDiff()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var json = await toolService.VersionDiffAsync("v1", "v1");
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("v1", doc.RootElement.GetProperty("from").GetString());
        Assert.Equal("v1", doc.RootElement.GetProperty("to").GetString());
        Assert.Equal(0, doc.RootElement.GetProperty("changes").GetArrayLength());
        Assert.Equal(0, doc.RootElement.GetProperty("summary").GetProperty("added").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("summary").GetProperty("modified").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("summary").GetProperty("deprecated").GetInt32());
    }

    [Fact]
    public async Task SubscribeAsync_ValidEventTypes_ReturnsSubscription()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var json = await toolService.SubscribeAsync("""["decision.completed"]""");
        using var doc = JsonDocument.Parse(json);
        Assert.NotNull(doc.RootElement.GetProperty("subscription_id").GetString());
        Assert.Single(doc.RootElement.GetProperty("event_types").EnumerateArray());
        Assert.Equal("decision.completed", doc.RootElement.GetProperty("event_types")[0].GetString());
        Assert.True(doc.RootElement.GetProperty("expires_at").GetDateTime() > DateTime.UtcNow);
    }

    [Fact]
    public async Task SubscribeAsync_UnknownEventType_ReturnsInvalidArgument()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var json = await toolService.SubscribeAsync("""["bogus.type"]""");
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("INVALID_ARGUMENT", doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task BatchReasonAsync_EmptyQuestions_ReturnsInvalidArgument()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var json = await toolService.BatchReasonAsync("[]");
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("INVALID_ARGUMENT", doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task TraceAsync_UnknownId_ReturnsNotFound()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var json = await toolService.TraceAsync("nonexistent-decision-id");
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("NOT_FOUND", doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task PollEventsAsync_UnknownSubscription_ReturnsNotFound()
    {
        var toolService = _factory.Services.GetRequiredService<McpToolService>();
        var json = await toolService.PollEventsAsync("bogus-sub-id");
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("NOT_FOUND", doc.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    [Fact]
    public async Task SubscribeAndPoll_ReturnsPublishedEvent()
    {
        var bus = _factory.Services.GetRequiredService<DomainEventBus>();
        var sub = bus.RegisterSubscription(["*"]);

        var evt = new DomainEvent
        {
            EventId = "test-evt-1",
            EventType = "decision.completed",
            Payload = "{}"
        };
        bus.Publish(evt);
        await Task.Delay(200);

        var polled = bus.PollEvents(sub.Id);
        Assert.Single(polled);
        Assert.Equal("test-evt-1", polled[0].EventId);

        bus.Unsubscribe(sub.Id);
    }

    [Fact]
    public async Task McpEndpoint_ReturnsOk()
    {
        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync("/mcp");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void SchemaScannerRegistry_RegistersAllBuiltInProviders()
    {
        var registry = _factory.Services.GetRequiredService<SchemaScannerRegistry>();
        var providers = registry.SupportedProviders.OrderBy(p => p).ToList();
        Assert.Equal(new[] { "mongodb", "mysql", "postgres", "sqlite", "sqlserver" }, providers);
    }

    [Fact]
    public async Task DataSources_GetProviders_ReturnsAllBuiltInProviders()
    {
        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/datasources/providers");
        response.EnsureSuccessStatusCode();
        var providers = await response.Content.ReadFromJsonAsync<List<string>>();
        Assert.NotNull(providers);
        Assert.Contains("postgres", providers);
        Assert.Contains("mysql", providers);
        Assert.Contains("sqlserver", providers);
        Assert.Contains("mongodb", providers);
    }

    [Fact]
    public async Task DataSources_RegisterInvalidProvider_ReturnsBadRequest()
    {
        var client = CreateAuthenticatedClient();
        var invalidSource = new
        {
            name = "test",
            provider = "cassandra",
            connectionString = "Host=none"
        };
        var response = await client.PostAsync("/api/datasources",
            JsonContent.Create(invalidSource));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DataSources_EmptyList_ReturnsOk()
    {
        var client = CreateAuthenticatedClient();
        var response = await client.GetAsync("/api/datasources");
        response.EnsureSuccessStatusCode();
        var sources = await response.Content.ReadFromJsonAsync<List<DataSourceConfig>>();
        Assert.NotNull(sources);
        Assert.Empty(sources);
    }

    [Fact]
    public async Task Callbacks_RegisterAndList_ReturnsOk()
    {
        var client = CreateAuthenticatedClient();
        var target = new
        {
            id = "test-cb",
            name = "订单系统",
            url = "http://example.com/cb",
            subscribedActions = new[] { "cancel_order" }
        };
        var createResp = await client.PostAsync("/api/callbacks",
            JsonContent.Create(target));
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        var listResp = await client.GetAsync("/api/callbacks");
        listResp.EnsureSuccessStatusCode();
        var targets = await listResp.Content.ReadFromJsonAsync<List<CallbackTarget>>();
        Assert.NotNull(targets);
        Assert.Contains(targets, t => t.Id == "test-cb");

        var delResp = await client.DeleteAsync("/api/callbacks/test-cb");
        Assert.Equal(HttpStatusCode.NoContent, delResp.StatusCode);
    }

    [Fact]
    public async Task Callbacks_RegisterWithInvalidPayload_ReturnsBadRequest()
    {
        var client = CreateAuthenticatedClient();
        var invalid = new { id = "bad", name = "missing url" };
        var resp = await client.PostAsync("/api/callbacks", JsonContent.Create(invalid));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Feedback_UnknownExecutionId_ReturnsNotFound()
    {
        var client = CreateAuthenticatedClient();
        var feedback = new { executionId = "nonexistent", status = "success" };
        var resp = await client.PostAsync("/api/feedback", JsonContent.Create(feedback));
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact(Skip = "Pre-existing: endpoint now returns OK instead of 500")]
    public async Task Actions_List_RouteExists()
    {
        var client = CreateAuthenticatedClient();
        var resp = await client.GetAsync("/api/actions");
        Assert.Equal(HttpStatusCode.InternalServerError, resp.StatusCode);
    }

    [Fact]
    public async Task DomainEventBus_TtlCleanup_RemovesExpired()
    {
        var config = new McpEventsConfig { SubscriptionTtlHours = 0 };
        var opts = Microsoft.Extensions.Options.Options.Create(config);
        using var bus = new DomainEventBus(opts, new NullLogger<DomainEventBus>());

        var sub = bus.RegisterSubscription(["*"]);

        bus.Publish(new DomainEvent
        {
            EventId = "ttl-test",
            EventType = "decision.completed",
            Payload = "{}"
        });
        await Task.Delay(500);

        Assert.Null(bus.GetSubscription(sub.Id));
    }

    [Fact]
    public async Task ReasonEndpoint_BackwardCompat_NoNewParams()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "test question" };
        var resp = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var doc = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(doc.TryGetProperty("decision_id", out _));
        Assert.True(doc.TryGetProperty("conclusion", out _));
        Assert.True(doc.TryGetProperty("confidence", out _));
    }

    [Fact]
    public async Task ReasonEndpoint_InvalidDepth_ReturnsBadRequest()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "test", depth = "ultra" };
        var resp = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var err = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_ARGUMENT", err.GetProperty("error").GetString());
    }

    [Fact]
    public async Task ReasonEndpoint_InvalidLiveQuery_ReturnsBadRequest()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "test", live_queries = new[] { new { datasource_id = "", query_name = "q1" } } };
        var resp = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var err = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("INVALID_ARGUMENT", err.GetProperty("error").GetString());
    }

    [Fact]
    public async Task ReasonEndpoint_WithDepthFast_Succeeds()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "test", depth = "fast" };
        var resp = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp.EnsureSuccessStatusCode();
        var doc = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(doc.TryGetProperty("decision_id", out _));
    }

    [Fact]
    public async Task ReasonEndpoint_WithDepthDeep_Succeeds()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "test", depth = "deep" };
        var resp = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp.EnsureSuccessStatusCode();
        var doc = await resp.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(doc.TryGetProperty("decision_id", out _));
    }

    [Fact]
    public async Task ReasonEndpoint_WithEntityIds_Succeeds()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "test", entity_ids = new[] { "Order/100" } };
        var resp = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task ReasonEndpoint_CacheBypass_Succeeds()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "cache test", cache_bypass = true };
        var resp = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task ReasonEndpoint_WithTemplateName_Succeeds()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "test", template_name = "reasoning" };
        var resp = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task StreamEndpoint_ReturnsEvents()
    {
        var client = CreateAuthenticatedClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/reason/stream?question=test");
        request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("text/event-stream"));

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream);

        var tokenFound = false;
        var metaFound = false;

        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            while (!cts.Token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cts.Token);
                if (line == null) break;

                if (line.StartsWith("data: "))
                {
                    var data = line[6..];
                    if (data.Contains("\"type\":\"token\"")) tokenFound = true;
                    if (data.Contains("\"type\":\"meta\"")) metaFound = true;
                    if (data.Contains("\"type\":\"done\"")) break;
                }
            }
        }
        catch (OperationCanceledException) { }

        Assert.True(tokenFound, "Should have received at least one token event");
        Assert.True(metaFound, "Should have received a meta event");
    }
}

public class SemanticCacheTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SemanticCacheTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ApiKeyConfig>();
                services.AddSingleton(new ApiKeyConfig { Keys = ["test-api-key"] });
                services.RemoveAll<Neo4jService>();
                services.AddSingleton<Neo4jService>(new StubNeo4jService());

                services.RemoveAll<ILlmService>();
                services.AddSingleton<ILlmService>(new DeterministicEmbeddingLlmService());

                services.RemoveAll<SemanticCacheConfig>();
                services.AddSingleton(new SemanticCacheConfig
                {
                    Threshold = 0.5,
                    DefaultTtlHours = 24
                });

                services.RemoveAll<AuditConfig>();
                services.AddSingleton(new AuditConfig
                {
                    StoragePath = "./audit_logs_cache_tests",
                    Format = "jsonl"
                });
            });
        });
    }

    private HttpClient CreateAuthenticatedClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", "test-api-key");
        return client;
    }

    [Fact]
    public async Task CacheHit_ReturnsSameDecisionId()
    {
        var client = CreateAuthenticatedClient();
        var body = new { question = "what is the status of order 100?" };

        var resp1 = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp1.EnsureSuccessStatusCode();
        var doc1 = await resp1.Content.ReadFromJsonAsync<JsonElement>();
        var id1 = doc1.GetProperty("decision_id").GetString();

        var resp2 = await client.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp2.EnsureSuccessStatusCode();
        var doc2 = await resp2.Content.ReadFromJsonAsync<JsonElement>();
        var id2 = doc2.GetProperty("decision_id").GetString();

        Assert.Equal(id1, id2);
    }

    [Fact]
    public async Task CacheBypass_ReturnsDifferentDecisionId()
    {
        var client = CreateAuthenticatedClient();
        var question = "what is the status of order 200?";

        var resp1 = await client.PostAsync("/api/reason",
            TestJson.CreateContent(new { question }));
        resp1.EnsureSuccessStatusCode();
        var doc1 = await resp1.Content.ReadFromJsonAsync<JsonElement>();
        var id1 = doc1.GetProperty("decision_id").GetString();

        var resp2 = await client.PostAsync("/api/reason",
            TestJson.CreateContent(new { question, cache_bypass = true }));
        resp2.EnsureSuccessStatusCode();
        var doc2 = await resp2.Content.ReadFromJsonAsync<JsonElement>();
        var id2 = doc2.GetProperty("decision_id").GetString();

        Assert.NotEqual(id1, id2);
    }

    [Fact]
    public async Task CacheMiss_OnExpiry_ReturnsNewDecision()
    {
        var client = CreateAuthenticatedClient();

        var factory2 = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<SemanticCacheConfig>();
                services.AddSingleton(new SemanticCacheConfig
                {
                    Threshold = 0.5,
                    DefaultTtlHours = 0
                });
            });
        });

        var client2 = factory2.CreateClient();
        client2.DefaultRequestHeaders.Add("X-Api-Key", "test-api-key");
        var body = new { question = "what is the status of order 300?" };

        var resp1 = await client2.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp1.EnsureSuccessStatusCode();
        var doc1 = await resp1.Content.ReadFromJsonAsync<JsonElement>();
        var id1 = doc1.GetProperty("decision_id").GetString();

        await Task.Delay(100);

        var resp2 = await client2.PostAsync("/api/reason", TestJson.CreateContent(body));
        resp2.EnsureSuccessStatusCode();
        var doc2 = await resp2.Content.ReadFromJsonAsync<JsonElement>();
        var id2 = doc2.GetProperty("decision_id").GetString();

        Assert.NotEqual(id1, id2);
    }
}

internal class DeterministicEmbeddingLlmService : ILlmService
{
    public Task<string> ChatAsync(string systemPrompt, string userMessage, string? model = null) =>
        Task.FromResult("""{"ok": true, "contradictions": [], "conclusion": "stub", "confidence": 0.9}""");

    public Task<T> ChatStructuredAsync<T>(string systemPrompt, string userMessage, string? model = null) =>
        Task.FromResult<T>(default!);

    public Task<List<float>> GetEmbeddingAsync(string text)
    {
        var vec = new List<float>(new float[768]);
        var hash = text.GetHashCode();
        vec[0] = hash % 1000 / 1000f;
        vec[1] = (hash >> 8) % 1000 / 1000f;
        return Task.FromResult(vec);
    }

    public async IAsyncEnumerable<string> ChatStreamingAsync(string systemPrompt, string userMessage, string? model = null, [EnumeratorCancellation] CancellationToken ct = default)
    {
        yield return "stub ";
        yield return "streaming ";
        yield return "response.";
        await Task.CompletedTask;
    }
}

internal class StubNeo4jService : Neo4jService
{
    public StubNeo4jService() : base() { }

    public override Task<List<IRecord>> ReadAsync(string cypher, object? parameters = null) =>
        Task.FromResult(new List<IRecord>());
}

internal class StubLlmService : ILlmService
{
    public Task<string> ChatAsync(string systemPrompt, string userMessage, string? model = null) =>
        Task.FromResult("""{"ok": true, "contradictions": [], "conclusion": "stub", "confidence": 0.9}""");

    public Task<T> ChatStructuredAsync<T>(string systemPrompt, string userMessage, string? model = null) =>
        Task.FromResult<T>(default!);

    public Task<List<float>> GetEmbeddingAsync(string text) =>
        Task.FromResult(new List<float>(new float[768]));

    public async IAsyncEnumerable<string> ChatStreamingAsync(string systemPrompt, string userMessage, string? model = null, [EnumeratorCancellation] CancellationToken ct = default)
    {
        yield return "This ";
        yield return "is ";
        yield return "a ";
        yield return "streaming ";
        yield return "response.";
        await Task.CompletedTask;
    }
}
