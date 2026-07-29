using System.Data.Common;
using MySqlConnector;
using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public class MySqlSchemaScanner : AdoSchemaScannerBase
{
    public override string Provider => "mysql";

    protected override DbConnection CreateConnection(DataSourceConfig source) =>
        new MySqlConnection(source.ConnectionString);

    protected override string DefaultSchema() => null!;

    protected override async Task<List<TableSchema>> LoadTablesAsync(DbConnection conn, DataSourceConfig source, CancellationToken ct)
    {
        var sql = """
            SELECT table_name, table_comment
            FROM information_schema.tables
            WHERE table_schema = @schema AND table_type = 'BASE TABLE'
            ORDER BY table_name
            """;
        var schema = ResolveSchema(source);

        var tables = new List<TableSchema>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParam(cmd, "@schema", schema);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var tableName = reader.GetString(0);
            if (!ShouldIncludeTable(source, tableName)) continue;

            tables.Add(new TableSchema
            {
                TableName = tableName,
                Description = !reader.IsDBNull(1) ? reader.GetString(1) : null,
                SourceDataSource = source.Name
            });
        }
        return tables;
    }

    protected override async Task<List<ColumnSchema>> LoadColumnsAsync(DbConnection conn, DataSourceConfig source, string tableName, CancellationToken ct)
    {
        var sql = """
            SELECT column_name, data_type, is_nullable,
                   column_key = 'PRI' AS is_pk
            FROM information_schema.columns
            WHERE table_schema = @schema AND table_name = @table
            ORDER BY ordinal_position
            """;

        var columns = new List<ColumnSchema>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParam(cmd, "@schema", ResolveSchema(source));
        AddParam(cmd, "@table", tableName);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            columns.Add(new ColumnSchema
            {
                Name = reader.GetString(0),
                DataType = NormalizeType(reader.GetString(1)),
                IsNullable = string.Equals(reader.GetString(2), "YES", StringComparison.OrdinalIgnoreCase),
                IsPrimaryKey = !reader.IsDBNull(3) && reader.GetBoolean(3)
            });
        }
        return columns;
    }

    protected override async Task<List<ForeignKey>> LoadForeignKeysAsync(DbConnection conn, DataSourceConfig source, string tableName, CancellationToken ct)
    {
        var schema = ResolveSchema(source);
        var fks = new List<ForeignKey>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT column_name, referenced_table_name, referenced_column_name
            FROM information_schema.key_column_usage
            WHERE table_schema = @schema AND table_name = @table
              AND referenced_table_name IS NOT NULL
            """;
        AddParam(cmd, "@schema", schema);
        AddParam(cmd, "@table", tableName);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            fks.Add(new ForeignKey
            {
                Column = reader.GetString(0),
                ReferencedTable = reader.GetString(1),
                ReferencedColumn = reader.GetString(2)
            });
        }
        return fks;
    }

    private static string ResolveSchema(DataSourceConfig source)
    {
        if (!string.IsNullOrEmpty(source.Schema)) return source.Schema;
        var cs = new MySqlConnectionStringBuilder(source.ConnectionString);
        return cs.Database ?? string.Empty;
    }

    public override async Task<List<ViewSchema>> ScanViewsAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        await using var conn = CreateConnection(source);
        await conn.OpenAsync(ct);

        var schema = ResolveSchema(source);
        var sql = """
            SELECT v.table_name, v.view_definition, t.table_comment
            FROM information_schema.views v
            LEFT JOIN information_schema.tables t ON t.table_schema = v.table_schema AND t.table_name = v.table_name
            WHERE v.table_schema = @schema
            ORDER BY v.table_name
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
                Definition = !reader.IsDBNull(1) ? reader.GetString(1) : null,
                Description = !reader.IsDBNull(2) ? reader.GetString(2) : null,
                Columns = await LoadColumnsAsync(conn, source, viewName, ct),
                SourceDataSource = source.Name
            });
        }
        return views;
    }

    public override async Task<List<ProcedureSchema>> ScanProceduresAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        await using var conn = CreateConnection(source);
        await conn.OpenAsync(ct);

        var schema = ResolveSchema(source);
        var sql = """
            SELECT r.routine_name, r.data_type,
                   p.parameter_name, p.data_type, p.parameter_mode
            FROM information_schema.routines r
            LEFT JOIN information_schema.parameters p
              ON p.specific_schema = r.routine_schema AND p.specific_name = r.routine_name
            WHERE r.routine_schema = @schema
              AND r.routine_type IN ('FUNCTION', 'PROCEDURE')
            ORDER BY r.routine_name, p.ordinal_position
            """;

        var procedures = new Dictionary<string, ProcedureSchema>();
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        AddParam(cmd, "@schema", schema);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var name = reader.GetString(0);
            if (!procedures.TryGetValue(name, out var proc))
            {
                proc = new ProcedureSchema
                {
                    ProcedureName = name,
                    ReturnType = !reader.IsDBNull(1) ? reader.GetString(1) : null,
                    SourceDataSource = source.Name
                };
                procedures[name] = proc;
            }

            if (!reader.IsDBNull(2))
            {
                proc.Parameters.Add(new ProcedureParameter
                {
                    Name = reader.GetString(2),
                    DataType = reader.GetString(3),
                    Direction = !reader.IsDBNull(4) ? reader.GetString(4) : "IN"
                });
            }
        }
        return procedures.Values.ToList();
    }

    protected override void AddParam(DbCommand cmd, string name, object value)
    {
        ((MySqlCommand)cmd).Parameters.AddWithValue(name, value);
    }
}
