using System.Text.Json;
using OntologyPlatform.SchemaScanner;

namespace OntologyPlatform.Services.Reasoning;

public class LiveQueryExecutor
{
    private readonly SchemaScannerRegistry _registry;
    private readonly SemaphoreSlim _throttle = new(3, 3);
    private readonly ILogger<LiveQueryExecutor> _logger;

    public LiveQueryExecutor(SchemaScannerRegistry registry, ILogger<LiveQueryExecutor> logger)
    {
        _registry = registry;
        _logger = logger;
    }

    public async Task<string> ExecuteAsync(List<LiveQueryDef> queries, CancellationToken ct = default)
    {
        if (queries == null || queries.Count == 0) return "";

        var results = new List<string>();
        var tasks = queries.Select(q => ExecuteSingleAsync(q, ct));
        var completed = await Task.WhenAll(tasks);

        return "=== Live Query Results ===\n" + string.Join("\n\n", completed.Where(r => !string.IsNullOrEmpty(r)));
    }

    private async Task<string> ExecuteSingleAsync(LiveQueryDef query, CancellationToken ct)
    {
        await _throttle.WaitAsync(ct);
        try
        {
            var source = _registry.GetDataSource(query.DatasourceId);
            if (source == null)
            {
                _logger.LogWarning("Live query: datasource {Id} not found", query.DatasourceId);
                return $"-- Datasource '{query.DatasourceId}' not found --";
            }

            var scanner = _registry.GetScanner(source.Provider);
            var tables = await scanner.ScanCustomQueryAsync(source, query.QueryName, query.QueryName, ct);
            return $"[{source.Name}:{query.QueryName}]\n{JsonSerializer.Serialize(tables)}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Live query failed for datasource {Id}, query {Name}", query.DatasourceId, query.QueryName);
            return $"-- Live query '{query.QueryName}' failed: {ex.Message} --";
        }
        finally
        {
            _throttle.Release();
        }
    }
}

public class LiveQueryDef
{
    public string DatasourceId { get; set; } = string.Empty;
    public string QueryName { get; set; } = string.Empty;
}
