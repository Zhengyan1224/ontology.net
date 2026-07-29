namespace OntologyPlatform.Services.Caching;

public class CacheCleanupWorker : BackgroundService
{
    private readonly SemanticCacheService _cache;
    private readonly ILogger<CacheCleanupWorker> _logger;

    public CacheCleanupWorker(SemanticCacheService cache, ILogger<CacheCleanupWorker> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Cache cleanup worker started, running every 1 hour");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
                _cache.RemoveExpired();
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cache cleanup error");
            }
        }
    }
}
