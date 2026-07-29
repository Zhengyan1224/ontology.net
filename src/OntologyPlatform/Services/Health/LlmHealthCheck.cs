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
            using var response = await _chatHttp.GetAsync("/models", ct);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy("Endpoint reachable")
                : HealthCheckResult.Degraded($"LLM returned {response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "LLM health check failed");
            return HealthCheckResult.Unhealthy(ex.Message);
        }
    }
}
