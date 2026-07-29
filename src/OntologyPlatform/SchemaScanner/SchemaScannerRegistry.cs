using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public class SchemaScannerRegistry
{
    private readonly Dictionary<string, ISchemaScanner> _scanners;
    private readonly ConcurrentDictionary<string, DataSourceConfig> _sources = new();
    private readonly ILogger<SchemaScannerRegistry> _logger;

    public SchemaScannerRegistry(IEnumerable<ISchemaScanner> scanners, IOptions<DataSourcesConfig> config, ILogger<SchemaScannerRegistry> logger)
    {
        _scanners = scanners.ToDictionary(s => s.Provider, StringComparer.OrdinalIgnoreCase);
        _logger = logger;
        foreach (var source in config.Value.Sources)
        {
            if (!string.IsNullOrEmpty(source.ConnectionString))
                _sources[source.Id] = source;
        }
    }

    public IEnumerable<string> SupportedProviders => _scanners.Keys;

    public IEnumerable<DataSourceConfig> ListDataSources() => _sources.Values;

    public DataSourceConfig? GetDataSource(string id) =>
        _sources.TryGetValue(id, out var s) ? s : null;

    public DataSourceConfig RegisterDataSource(DataSourceConfig source)
    {
        if (string.IsNullOrEmpty(source.Id))
            source.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrEmpty(source.Name))
            throw new ArgumentException("DataSource name is required");
        if (string.IsNullOrEmpty(source.Provider))
            throw new ArgumentException("DataSource provider is required");
        if (!_scanners.ContainsKey(source.Provider))
            throw new ArgumentException($"Unsupported provider '{source.Provider}'. Supported: {string.Join(", ", SupportedProviders)}");

        if (!string.IsNullOrEmpty(source.CustomFilters))
        {
            try
            {
                FilterPredicate.Parse(source.CustomFilters);
            }
            catch (JsonException ex)
            {
                throw new ArgumentException($"CustomFilters JSON parse error: {ex.Message}", ex);
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException($"INVALID_FILTER: {ex.Message}", ex);
            }
        }

        if (source.CustomQueries != null)
        {
            foreach (var kvp in source.CustomQueries)
            {
                var trimmed = kvp.Value.TrimStart();
                if (!trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) &&
                    !trimmed.StartsWith("WITH", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException($"INVALID_QUERY: Custom query '{kvp.Key}' must start with SELECT or WITH (CTE)");
                }
            }
        }

        source.LastScanAt = null;
        _sources[source.Id] = source;
        return source;
    }

    public bool RemoveDataSource(string id) => _sources.TryRemove(id, out _);

    public ISchemaScanner GetScanner(string provider)
    {
        return _scanners.TryGetValue(provider, out var s)
            ? s
            : throw new ArgumentException($"Unknown provider '{provider}'");
    }

    public void RegisterPluginScanner(string providerName, ISchemaScanner scanner)
    {
        _scanners[providerName] = scanner;
    }

    public void ClearPluginScanners()
    {
        var builtInProviders = new[] { "postgres", "mysql", "sqlserver", "mongodb", "sqlite" };
        var keysToRemove = _scanners.Keys
            .Where(k => !builtInProviders.Contains(k, StringComparer.OrdinalIgnoreCase))
            .ToList();
        foreach (var key in keysToRemove)
        {
            _scanners.Remove(key);
        }
    }

    public async Task<List<TableSchema>> ScanWithFiltersAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        var scanner = GetScanner(source.Provider);
        var tables = await scanner.ScanAsync(source, ct);

        var filter = !string.IsNullOrEmpty(source.CustomFilters)
            ? FilterPredicate.Parse(source.CustomFilters)
            : null;

        if (filter != null)
        {
            tables = tables.Where(filter.Matches).ToList();
        }

        return tables;
    }

    public async Task<List<ViewSchema>> ScanViewsWithFiltersAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        var scanner = GetScanner(source.Provider);
        var views = await scanner.ScanViewsAsync(source, ct);

        var filter = !string.IsNullOrEmpty(source.CustomFilters)
            ? FilterPredicate.Parse(source.CustomFilters)
            : null;

        if (filter != null)
        {
            views = views.Where(v => filter.MatchesName(v.ViewName)).ToList();
        }

        return views;
    }

    public async Task<List<ProcedureSchema>> ScanProceduresWithFiltersAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        var scanner = GetScanner(source.Provider);
        var procedures = await scanner.ScanProceduresAsync(source, ct);

        var filter = !string.IsNullOrEmpty(source.CustomFilters)
            ? FilterPredicate.Parse(source.CustomFilters)
            : null;

        if (filter != null)
        {
            procedures = procedures.Where(p => filter.MatchesName(p.ProcedureName)).ToList();
        }

        return procedures;
    }

    public async Task<List<TableSchema>> ScanCustomQueriesAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        var scanner = GetScanner(source.Provider);
        var tables = new List<TableSchema>();

        if (source.CustomQueries != null)
        {
            foreach (var kvp in source.CustomQueries)
            {
                var results = await scanner.ScanCustomQueryAsync(source, kvp.Key, kvp.Value, ct);
                tables.AddRange(results);
            }
        }

        return tables;
    }
}
