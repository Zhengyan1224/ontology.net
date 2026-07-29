namespace OntologyPlatform.Models;

public class TableSchema
{
    public string TableName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SourceDataSource { get; set; }
    public List<ColumnSchema> Columns { get; set; } = [];
    public List<ForeignKey> ForeignKeys { get; set; } = [];
}

public class ColumnSchema
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public bool IsPrimaryKey { get; set; }
    public bool IsNullable { get; set; }
    public string? Note { get; set; }
}

public class ForeignKey
{
    public string Column { get; set; } = string.Empty;
    public string ReferencedTable { get; set; } = string.Empty;
    public string ReferencedColumn { get; set; } = string.Empty;
}

public class ViewSchema
{
    public string ViewName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<ColumnSchema> Columns { get; set; } = [];
    public string? SourceDataSource { get; set; }
    public string? Definition { get; set; }
}

public class ProcedureSchema
{
    public string ProcedureName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<ProcedureParameter> Parameters { get; set; } = [];
    public string? ReturnType { get; set; }
    public string? SourceDataSource { get; set; }
}

public class ProcedureParameter
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public string? Direction { get; set; }
}
