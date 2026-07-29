using System.Data.Common;
using Oracle.ManagedDataAccess.Client;
using OntologyPlatform.Models;
using OntologyPlatform.SchemaScanner;

namespace OracleScannerPlugin;

public class OracleSchemaScanner : AdoSchemaScannerBase
{
    public override string Provider => "oracle";

    protected override DbConnection CreateConnection(DataSourceConfig source) =>
        new OracleConnection(source.ConnectionString);

    protected override string DefaultSchema() => null!;

    private static string ResolveSchema(DataSourceConfig source)
    {
        if (!string.IsNullOrEmpty(source.Schema)) return source.Schema.ToUpperInvariant();
        return GetCurrentUser(source);
    }

    private static string GetCurrentUser(DataSourceConfig source)
    {
        try
        {
            using var conn = new OracleConnection(source.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT SYS_CONTEXT('USERENV', 'CURRENT_USER') FROM DUAL";
            return (cmd.ExecuteScalar() as string ?? "").ToUpperInvariant();
        }
        catch
        {
            return "";
        }
    }

    protected override async Task<List<TableSchema>> LoadTablesAsync(DbConnection conn, DataSourceConfig source, CancellationToken ct)
    {
        var schema = ResolveSchema(source);
        var sql = """
            SELECT t.table_name, c.comments
            FROM all_tables t
            LEFT JOIN all_tab_comments c ON c.table_name = t.table_name AND c.owner = t.owner AND c.table_type = 'TABLE'
            WHERE t.owner = :owner
            ORDER BY t.table_name
            """;

        var tables = new List<TableSchema>();
        await using var cmd = (OracleCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add(new OracleParameter("owner", schema));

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
        var schema = ResolveSchema(source);
        var sql = """
            SELECT c.column_name, c.data_type, c.nullable,
                   (SELECT COUNT(*) FROM all_constraints pk
                    JOIN all_cons_columns pkcc ON pkcc.constraint_name = pk.constraint_name AND pkcc.owner = pk.owner
                    WHERE pk.constraint_type = 'P' AND pk.owner = :owner AND pk.table_name = :table
                      AND pkcc.column_name = c.column_name) AS is_pk
            FROM all_tab_columns c
            WHERE c.owner = :owner AND c.table_name = :table
            ORDER BY c.column_id
            """;

        var columns = new List<ColumnSchema>();
        await using var cmd = (OracleCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add(new OracleParameter("owner", schema));
        cmd.Parameters.Add(new OracleParameter("table", tableName));

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            columns.Add(new ColumnSchema
            {
                Name = reader.GetString(0),
                DataType = NormalizeType(reader.GetString(1)),
                IsNullable = reader.GetString(2) == "Y",
                IsPrimaryKey = !reader.IsDBNull(3) && reader.GetInt32(3) > 0
            });
        }
        return columns;
    }

    protected override async Task<List<ForeignKey>> LoadForeignKeysAsync(DbConnection conn, DataSourceConfig source, string tableName, CancellationToken ct)
    {
        var schema = ResolveSchema(source);
        var sql = """
            SELECT fkcc.column_name, pkcc.table_name AS ref_table, pkcc.column_name AS ref_column
            FROM all_constraints fk
            JOIN all_cons_columns fkcc ON fkcc.constraint_name = fk.constraint_name AND fkcc.owner = fk.owner
            JOIN all_constraints pk ON pk.constraint_name = fk.r_constraint_name AND pk.owner = fk.owner
            JOIN all_cons_columns pkcc ON pkcc.constraint_name = pk.constraint_name AND pkcc.owner = pk.owner
            WHERE fk.constraint_type = 'R' AND fk.owner = :owner AND fk.table_name = :table
            """;

        var keys = new List<ForeignKey>();
        await using var cmd = (OracleCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add(new OracleParameter("owner", schema));
        cmd.Parameters.Add(new OracleParameter("table", tableName));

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

    public override async Task<List<ViewSchema>> ScanViewsAsync(DataSourceConfig source, CancellationToken ct = default)
    {
        await using var conn = CreateConnection(source);
        await conn.OpenAsync(ct);

        var schema = ResolveSchema(source);
        var sql = """
            SELECT v.view_name, v.text, c.comments
            FROM all_views v
            LEFT JOIN all_tab_comments c ON c.table_name = v.view_name AND c.owner = v.owner AND c.table_type = 'VIEW'
            WHERE v.owner = :owner
            ORDER BY v.view_name
            """;

        var views = new List<ViewSchema>();
        await using var cmd = (OracleCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add(new OracleParameter("owner", schema));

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
            SELECT p.object_name, p.procedure_name,
                   a.argument_name, a.data_type, a.in_out
            FROM all_procedures p
            LEFT JOIN all_arguments a ON a.object_name = p.object_name AND a.owner = p.owner
            WHERE p.owner = :owner
            ORDER BY p.object_name, p.procedure_name, a.position
            """;

        var procedures = new Dictionary<string, ProcedureSchema>();
        await using var cmd = (OracleCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.Add(new OracleParameter("owner", schema));

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var objName = reader.GetString(0);
            var procName = !reader.IsDBNull(1) ? $"{objName}.{reader.GetString(1)}" : objName;

            if (!procedures.TryGetValue(procName, out var proc))
            {
                proc = new ProcedureSchema
                {
                    ProcedureName = procName,
                    SourceDataSource = source.Name
                };
                procedures[procName] = proc;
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
        var oracleName = name.StartsWith(":") ? name.Substring(1) : name;
        ((OracleCommand)cmd).Parameters.Add(new OracleParameter(oracleName, value));
    }
}
