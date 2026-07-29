using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OntologyPlatform.Services.Health;

public class Neo4jHealthCheck : IHealthCheck
{
    private readonly Neo4jService _neo4j;
    private readonly ILogger<Neo4jHealthCheck> _logger;

    public Neo4jHealthCheck(Neo4jService neo4j, ILogger<Neo4jHealthCheck> logger)
    {
        _neo4j = neo4j;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            await _neo4j.ReadAsync("MATCH (n) RETURN count(n) AS cnt LIMIT 1");
            return HealthCheckResult.Healthy("Connected");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Neo4j health check failed");
            return HealthCheckResult.Unhealthy(ex.Message);
        }
    }
}
