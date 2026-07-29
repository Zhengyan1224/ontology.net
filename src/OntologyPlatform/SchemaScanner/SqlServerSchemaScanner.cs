using System.Data.Common;
using Microsoft.Data.SqlClient;
using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public class SqlServerSchemaScanner : AdoSchemaScannerBase
{
    public override string Provider => "sqlserver";

    protected override DbConnection CreateConnection(DataSourceConfig source) =>
        new SqlConnection(source.ConnectionString);

    protected override string DefaultSchema() => "dbo";

    protected override async Task<List<TableSchema>> LoadTablesAsync(DbConnection conn, DataSourceConfig source, CancellationToken ct)
    {
        var sql = """
            SELECT t.name, ep.value
            FROM sys.tables t
            LEFT JOIN sys.schemas s ON s.schema_id = t.schema_id
            LEFT JOIN sys.extended_properties ep ON ep.major_id = t.object_id AND ep.minor_id = 0 AND ep.name = 'MS_Description'
            WHERE s.name = @schema
            ORDER BY t.name
            """;

        var tables = new List<TableSchema>();
        await using var cmd = (SqlCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@schema", source.Schema ?? "dbo");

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
            SELECT c.name, ty.name,
                   c.is_nullable,
                   EXISTS (SELECT 1 FROM sys.index_columns ic
                           JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
                           WHERE i.is_primary_key = 1 AND ic.object_id = c.object_id AND ic.column_id = c.column_id) AS is_pk
            FROM sys.columns c
            JOIN sys.types ty ON ty.user_type_id = c.user_type_id
            JOIN sys.tables t ON t.object_id = c.object_id
            JOIN sys.schemas s ON s.schema_id = t.schema_id
            WHERE s.name = @schema AND t.name = @table
            ORDER BY c.column_id
            """;

        var columns = new List<ColumnSchema>();
        await using var cmd = (SqlCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@schema", source.Schema ?? "dbo");
        cmd.Parameters.AddWithValue("@table", tableName);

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

    protected override async Task<List<ForeignKey>> LoadForeignKeysAsync(DbConnection conn, DataSourceConfig source, string tableName, CancellationToken ct)
    {
        var sql = """
            SELECT col.name AS column_name, ref.name AS ref_table, ref_col.name AS ref_column
            FROM sys.foreign_keys fk
            JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
            JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
            JOIN sys.tables ref ON ref.object_id = fkc.referenced_object_id
            JOIN sys.columns ref_col ON ref_col.object_id = ref.object_id AND ref_col.column_id = fkc.referenced_column_id
            JOIN sys.tables parent ON parent.object_id = fk.parent_object_id
            JOIN sys.schemas s ON s.schema_id = parent.schema_id
            WHERE s.name = @schema AND parent.name = @table
            """;

        var keys = new List<ForeignKey>();
        await using var cmd = (SqlCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@schema", source.Schema ?? "dbo");
        cmd.Parameters.AddWithValue("@table", tableName);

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

        var schema = source.Schema ?? "dbo";
        var sql = """
            SELECT v.name, m.definition, ep.value
            FROM sys.views v
            JOIN sys.sql_modules m ON m.object_id = v.object_id
            LEFT JOIN sys.schemas s ON s.schema_id = v.schema_id
            LEFT JOIN sys.extended_properties ep ON ep.major_id = v.object_id AND ep.minor_id = 0 AND ep.name = 'MS_Description'
            WHERE s.name = @schema
            ORDER BY v.name
            """;

        var views = new List<ViewSchema>();
        await using var cmd = (SqlCommand)conn.CreateCommand();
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

        var schema = source.Schema ?? "dbo";
        var sql = """
            SELECT p.name, r.type, r.data_type,
                   par.name, ty.name, par.is_output
            FROM sys.procedures p
            LEFT JOIN sys.schemas s ON s.schema_id = p.schema_id
            LEFT JOIN sys.parameters par ON par.object_id = p.object_id
            LEFT JOIN sys.types ty ON ty.user_type_id = par.user_type_id
            LEFT JOIN (SELECT r.object_id, r.type, r.data_type
                       FROM sys.objects o
                       JOIN sys.columns c ON c.object_id = o.object_id
                       JOIN sys.types ty ON ty.user_type_id = c.user_type_id
                       WHERE o.type IN ('FN', 'IF', 'TF', 'FS', 'FT')) r ON r.object_id = p.object_id
            WHERE s.name = @schema AND p.type = 'P'
            ORDER BY p.name, par.parameter_id
            """;

        var procedures = new Dictionary<string, ProcedureSchema>();
        await using var cmd = (SqlCommand)conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@schema", schema);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var name = reader.GetString(0);
            if (!procedures.TryGetValue(name, out var proc))
            {
                proc = new ProcedureSchema
                {
                    ProcedureName = name,
                    SourceDataSource = source.Name
                };
                procedures[name] = proc;
            }

            if (!reader.IsDBNull(3))
            {
                proc.Parameters.Add(new ProcedureParameter
                {
                    Name = reader.GetString(3),
                    DataType = reader.GetString(4),
                    Direction = reader.GetBoolean(5) ? "OUT" : "IN"
                });
            }
        }
        return procedures.Values.ToList();
    }

    protected override void AddParam(DbCommand cmd, string name, object value)
    {
        ((SqlCommand)cmd).Parameters.AddWithValue(name, value);
    }
}
