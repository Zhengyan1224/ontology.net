using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OntologyPlatform.Services.Health;

public class LlmHealthCheck : IHealthCheck
{
    private readonly HttpClient _chatHttp;
    private readonly ILogger<LlmHealthCheck> _logger;

    public LlmHealthCheck(IHttpClientFactory httpFactory, LlmConfig config, ILogger<LlmHealthCheck> logger)
    {
        _chatHttp = httpFactory.CreateClient("LlmChat");
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(5));
            using var response = await _chatHttp.GetAsync("/models", cts.Token);
            return response.StatusCode switch
            {
                System.Net.HttpStatusCode.OK => HealthCheckResult.Healthy("LLM endpoint reachable"),
                System.Net.HttpStatusCode.NotFound => HealthCheckResult.Healthy("LLM endpoint reachable (no /models endpoint)"),
                System.Net.HttpStatusCode.Unauthorized => HealthCheckResult.Degraded("LLM endpoint reachable, auth failed"),
                _ => HealthCheckResult.Degraded($"LLM returned {response.StatusCode}")
            };
        }
        catch (OperationCanceledException)
        {
            return HealthCheckResult.Degraded("LLM endpoint timeout after 5s");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LLM health check failed");
            return HealthCheckResult.Unhealthy(ex.Message);
        }
    }
}
