using System.Data.Common;
using Npgsql;
using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public class PostgresSchemaScanner : AdoSchemaScannerBase
{
    public override string Provider => "postgres";

    protected override DbConnection CreateConnection(DataSourceConfig source) =>
        new NpgsqlConnection(source.ConnectionString);

    protected override string DefaultSchema() => "public";

    protected override async Task<List<TableSchema>> LoadTablesAsync(DbConnection conn, DataSourceConfig source, CancellationToken ct)
    {
        var sql = """
            SELECT t.table_name, d.description
            FROM information_schema.tables t
            LEFT JOIN pg_catalog.pg_class c ON c.relname = t.table_name
            LEFT JOIN pg_catalog.pg_namespace n ON n.nspname = t.table_schema AND n.oid = c.relnamespace
            LEFT JOIN pg_catalog.pg_description d ON d.objoid = c.oid AND d.objsubid = 0
            WHERE t.table_schema = @schema AND t.table_type = 'BASE TABLE'
            ORDER BY t.table_name
            """;

        var tables = new List<TableSchema>();
        await using var cmd = (NpgsqlCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@schema", source.Schema ?? "public");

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

    public override async Task<List<ViewSchema>> ScanViewsAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        await using var conn = CreateConnection(source);
        await conn.OpenAsync(ct);

        var schema = source.Schema ?? "public";
        var sql = """
            SELECT v.viewname, v.definition, d.description
            FROM pg_catalog.pg_views v
            LEFT JOIN pg_catalog.pg_class c ON c.relname = v.viewname
            LEFT JOIN pg_catalog.pg_namespace n ON n.nspname = v.schemaname AND n.oid = c.relnamespace
            LEFT JOIN pg_catalog.pg_description d ON d.objoid = c.oid AND d.objsubid = 0
            WHERE v.schemaname = @schema
            ORDER BY v.viewname
            """;

        var views = new List<ViewSchema>();
        await using var cmd = (NpgsqlCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@schema", schema);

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

        var schema = source.Schema ?? "public";
        var sql = """
            SELECT r.routine_name, r.data_type,
                   p.parameter_name, p.data_type, p.parameter_mode
            FROM information_schema.routines r
            LEFT JOIN information_schema.parameters p
              ON p.specific_schema = r.specific_schema AND p.specific_name = r.specific_name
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
        ((NpgsqlCommand)cmd).Parameters.AddWithValue(name, value);
    }
}
