using System.Data;
using System.Data.Common;
using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public abstract class AdoSchemaScannerBase : ISchemaScanner
{
    public abstract string Provider { get; }

    protected abstract DbConnection CreateConnection(DataSourceConfig source);

    public async Task<List<TableSchema>> ScanAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        await using var conn = CreateConnection(source);
        await conn.OpenAsync(ct);

        var tables = await LoadTablesAsync(conn, source, ct);
        foreach (var table in tables)
        {
            table.Columns = await LoadColumnsAsync(conn, source, table.TableName, ct);
            table.ForeignKeys = await LoadForeignKeysAsync(conn, source, table.TableName, ct);
        }
        return tables;
    }

    public async Task<bool> TestConnectionAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        try
        {
            await using var conn = CreateConnection(source);
            await conn.OpenAsync(ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

    protected abstract Task<List<TableSchema>> LoadTablesAsync(DbConnection conn, DataSourceConfig source, CancellationToken ct);

    protected static bool ShouldIncludeTable(DataSourceConfig source, string tableName)
    {
        if (source.ExcludeTables?.Any(t => string.Equals(t, tableName, StringComparison.OrdinalIgnoreCase)) == true)
            return false;
        if (source.IncludeTables?.Count > 0 && !source.IncludeTables.Any(t => string.Equals(t, tableName, StringComparison.OrdinalIgnoreCase)))
            return false;
        return true;
    }

    protected virtual async Task<List<ColumnSchema>> LoadColumnsAsync(DbConnection conn, DataSourceConfig source, string tableName, CancellationToken ct)
    {
        var sql = """
            SELECT column_name, data_type,
                   is_nullable = 'YES',
                   EXISTS (
                       SELECT 1 FROM information_schema.table_constraints tc
                       JOIN information_schema.key_column_usage kcu
                         ON tc.constraint_name = kcu.constraint_name AND tc.table_schema = kcu.table_schema
                       WHERE tc.constraint_type = 'PRIMARY KEY'
                         AND kcu.table_name = @table AND kcu.column_name = information_schema.columns.column_name
                   ) AS is_pk
            FROM information_schema.columns
            WHERE table_schema = @schema AND table_name = @table
            ORDER BY ordinal_position
            """;

        var columns = new List<ColumnSchema>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParam(cmd, "@schema", source.Schema ?? DefaultSchema());
        AddParam(cmd, "@table", tableName);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            columns.Add(new ColumnSchema
            {
                Name = reader.GetString(0),
                DataType = NormalizeType(reader.GetString(1)),
                IsNullable = reader.GetBoolean(2),
                IsPrimaryKey = !reader.IsDBNull(3) && reader.GetBoolean(3)
            });
        }
        return columns;
    }

    protected virtual async Task<List<ForeignKey>> LoadForeignKeysAsync(DbConnection conn, DataSourceConfig source, string tableName, CancellationToken ct)
    {
        var sql = """
            SELECT kcu.column_name, ccu.table_name AS ref_table, ccu.column_name AS ref_column
            FROM information_schema.table_constraints tc
            JOIN information_schema.key_column_usage kcu
              ON tc.constraint_name = kcu.constraint_name AND tc.table_schema = kcu.table_schema
            JOIN information_schema.constraint_column_usage ccu
              ON tc.constraint_name = ccu.constraint_name AND tc.table_schema = ccu.constraint_schema
            WHERE tc.constraint_type = 'FOREIGN KEY'
              AND tc.table_schema = @schema AND tc.table_name = @table
            """;

        var keys = new List<ForeignKey>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParam(cmd, "@schema", source.Schema ?? DefaultSchema());
        AddParam(cmd, "@table", tableName);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            keys.Add(new ForeignKey
            {
                Column = reader.GetString(0),
                ReferencedTable = reader.GetString(1),
                ReferencedColumn = reader.GetString(2)
            });
        }
        return keys;
    }

    protected abstract string DefaultSchema();

    protected abstract void AddParam(DbCommand cmd, string name, object value);

    public async Task<List<TableSchema>> ScanCustomQueryAsync(DataSourceConfig source, string name, string sql, CancellationToken ct = default)
    {
        await using var conn = CreateConnection(source);
        await conn.OpenAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        var columns = new List<ColumnSchema>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var schemaTable = await reader.GetColumnSchemaAsync(ct);
        for (int i = 0; i < schemaTable.Count; i++)
        {
            columns.Add(new ColumnSchema
            {
                Name = schemaTable[i].ColumnName ?? $"col{i}",
                DataType = NormalizeType(schemaTable[i].DataTypeName ?? "string"),
                IsNullable = schemaTable[i].AllowDBNull ?? true
            });
        }

        return
        [
            new TableSchema
            {
                TableName = $"query:{name}",
                Columns = columns,
                SourceDataSource = source.Name,
                Description = $"Custom query: {name}"
            }
        ];
    }

    public virtual async Task<List<ViewSchema>> ScanViewsAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        await using var conn = CreateConnection(source);
        await conn.OpenAsync(ct);

        var schema = source.Schema ?? DefaultSchema();
        var sql = """
            SELECT table_name
            FROM information_schema.tables
            WHERE table_schema = @schema AND table_type = 'VIEW'
            ORDER BY table_name
            """;

        var views = new List<ViewSchema>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParam(cmd, "@schema", schema);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var viewName = reader.GetString(0);
            views.Add(new ViewSchema
            {
                ViewName = viewName,
                Columns = await LoadColumnsAsync(conn, source, viewName, ct),
                SourceDataSource = source.Name
            });
        }
        return views;
    }

    public virtual async Task<List<ProcedureSchema>> ScanProceduresAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        await using var conn = CreateConnection(source);
        await conn.OpenAsync(ct);

        var schema = source.Schema ?? DefaultSchema();
        var sql = """
            SELECT r.routine_name, r.routine_type, r.data_type
            FROM information_schema.routines r
            WHERE r.routine_schema = @schema AND r.routine_type IN ('FUNCTION', 'PROCEDURE')
            ORDER BY r.routine_name
            """;

        var procedures = new List<ProcedureSchema>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParam(cmd, "@schema", schema);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            procedures.Add(new ProcedureSchema
            {
                ProcedureName = reader.GetString(0),
                ReturnType = !reader.IsDBNull(2) ? reader.GetString(2) : null,
                SourceDataSource = source.Name
            });
        }
        return procedures;
    }

    protected static string NormalizeType(string dbType)
    {
        var t = dbType.ToLowerInvariant();
        if (t.Contains("int") && !t.Contains("bigint")) return "int";
        if (t.Contains("bigint") || t.Contains("serial8")) return "long";
        if (t.Contains("serial")) return "int";
        if (t.Contains("decimal") || t.Contains("numeric") || t.Contains("money")) return "decimal";
        if (t.Contains("double") || t.Contains("real") || t.Contains("float")) return "double";
        if (t.Contains("bool")) return "bool";
        if (t.Contains("date") || t.Contains("timestamp") || t.Contains("time")) return "datetime";
        if (t.Contains("uuid") || t.Contains("uniqueidentifier")) return "guid";
        if (t.Contains("json") || t.Contains("xml")) return "json";
        if (t.Contains("bytea") || t.Contains("binary") || t.Contains("blob")) return "bytes";
        if (t.Contains("text") || t.Contains("varchar") || t.Contains("char")) return "string";
        return "string";
    }
}
