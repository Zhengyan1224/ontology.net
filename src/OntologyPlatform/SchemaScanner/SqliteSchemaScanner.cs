using System.Data.Common;
using Microsoft.Data.Sqlite;
using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public class SqliteSchemaScanner : AdoSchemaScannerBase
{
    public override string Provider => "sqlite";

    protected override DbConnection CreateConnection(DataSourceConfig source) =>
        new SqliteConnection(source.ConnectionString);

    protected override string DefaultSchema() => "main";

    protected override async Task<List<TableSchema>> LoadTablesAsync(DbConnection conn, DataSourceConfig source, CancellationToken ct)
    {
        var sql = """
            SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'
            UNION
            SELECT name FROM sqlite_temp_master WHERE type='table' AND name NOT LIKE 'sqlite_%'
            ORDER BY name
            """;

        var tables = new List<TableSchema>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var tableName = reader.GetString(0);
            if (!ShouldIncludeTable(source, tableName)) continue;

            tables.Add(new TableSchema
            {
                TableName = tableName,
                SourceDataSource = source.Name
            });
        }
        return tables;
    }

    protected override async Task<List<ColumnSchema>> LoadColumnsAsync(DbConnection conn, DataSourceConfig source, string tableName, CancellationToken ct)
    {
        var columns = new List<ColumnSchema>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info(\"{tableName}\")";

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            columns.Add(new ColumnSchema
            {
                Name = reader.GetString(1),
                DataType = NormalizeType(!reader.IsDBNull(2) ? reader.GetString(2) : "text"),
                IsNullable = !reader.GetBoolean(3),
                IsPrimaryKey = reader.GetInt64(5) > 0
            });
        }
        return columns;
    }

    protected override async Task<List<ForeignKey>> LoadForeignKeysAsync(DbConnection conn, DataSourceConfig source, string tableName, CancellationToken ct)
    {
        var keys = new List<ForeignKey>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = $"PRAGMA foreign_key_list(\"{tableName}\")";

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            keys.Add(new ForeignKey
            {
                Column = reader.GetString(3),
                ReferencedTable = reader.GetString(2),
                ReferencedColumn = reader.GetString(4)
            });
        }
        return keys;
    }

    protected override void AddParam(DbCommand cmd, string name, object value)
    {
        ((SqliteCommand)cmd).Parameters.AddWithValue(name, value);
    }
}
