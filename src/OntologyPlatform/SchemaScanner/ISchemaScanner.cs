using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public interface ISchemaScanner
{
    string Provider { get; }
    Task<List<TableSchema>> ScanAsync(DataSourceConfig source, CancellationToken ct = default);
    Task<bool> TestConnectionAsync(DataSourceConfig source, CancellationToken ct = default);
    Task<List<ViewSchema>> ScanViewsAsync(DataSourceConfig source, CancellationToken ct = default) =>
        Task.FromResult(new List<ViewSchema>());
    Task<List<ProcedureSchema>> ScanProceduresAsync(DataSourceConfig source, CancellationToken ct = default) =>
        Task.FromResult(new List<ProcedureSchema>());
    Task<List<TableSchema>> ScanCustomQueryAsync(DataSourceConfig source, string name, string sql, CancellationToken ct = default) =>
        Task.FromResult(new List<TableSchema>());
}

public class DataSourceConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
    public string? Schema { get; set; }
    public List<string>? IncludeTables { get; set; }
    public List<string>? ExcludeTables { get; set; }
    public bool DriftScanEnabled { get; set; } = true;
    public DateTime? LastScanAt { get; set; }
    public bool ScanViews { get; set; }
    public bool ScanProcedures { get; set; }
    public string? Group { get; set; }
    public string? CustomFilters { get; set; }
    public Dictionary<string, string>? CustomQueries { get; set; }
}

public class DataSourceRegistrationResult
{
    public string Id { get; set; } = string.Empty;
    public bool Connected { get; set; }
    public int TableCount { get; set; }
    public string? Error { get; set; }
}
