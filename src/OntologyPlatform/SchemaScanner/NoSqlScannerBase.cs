using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public abstract class NoSqlScannerBase : ISchemaScanner
{
    public abstract string Provider { get; }

    public abstract Task<List<TableSchema>> ScanAsync(DataSourceConfig source, CancellationToken ct = default);

    public abstract Task<bool> TestConnectionAsync(DataSourceConfig source, CancellationToken ct = default);

    public Task<List<ViewSchema>> ScanViewsAsync(DataSourceConfig source, CancellationToken ct = default) =>
        Task.FromResult(new List<ViewSchema>());

    public Task<List<ProcedureSchema>> ScanProceduresAsync(DataSourceConfig source, CancellationToken ct = default) =>
        Task.FromResult(new List<ProcedureSchema>());

    public Task<List<TableSchema>> ScanCustomQueryAsync(DataSourceConfig source, string name, string sql, CancellationToken ct = default) =>
        Task.FromResult(new List<TableSchema>());
}
