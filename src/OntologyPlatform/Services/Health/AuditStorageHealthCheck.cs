using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OntologyPlatform.Services.Health;

public class AuditStorageHealthCheck : IHealthCheck
{
    private readonly AuditConfig _config;
    private readonly ILogger<AuditStorageHealthCheck> _logger;

    public AuditStorageHealthCheck(AuditConfig config, ILogger<AuditStorageHealthCheck> logger)
    {
        _config = config;
        _logger = logger;
    }

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            var dir = _config.StoragePath;
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var testFile = Path.Combine(dir, ".health_check");
            File.WriteAllText(testFile, "ok");
            File.Delete(testFile);

            return Task.FromResult(HealthCheckResult.Healthy("Writable"));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Audit storage health check failed");
            return Task.FromResult(HealthCheckResult.Unhealthy(ex.Message));
        }
    }
}
