using System.Text.RegularExpressions;
using System.Text.Json;
using OntologyPlatform.Models;

namespace OntologyPlatform.SchemaScanner;

public class FilterPredicate
{
    public string? IncludeTableRegex { get; private set; }
    public string? ExcludeTableRegex { get; private set; }
    public int? MinColumns { get; private set; }
    public int? MaxColumns { get; private set; }

    public static FilterPredicate? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var filter = new FilterPredicate();
        var allowedFields = new HashSet<string> { "includeTableRegex", "excludeTableRegex", "minColumns", "maxColumns" };

        foreach (var prop in root.EnumerateObject())
        {
            if (!allowedFields.Contains(prop.Name))
                throw new ArgumentException($"Unknown filter field '{prop.Name}'. Allowed: {string.Join(", ", allowedFields)}");

            switch (prop.Name)
            {
                case "includeTableRegex":
                    filter.IncludeTableRegex = prop.Value.GetString();
                    break;
                case "excludeTableRegex":
                    filter.ExcludeTableRegex = prop.Value.GetString();
                    break;
                case "minColumns":
                    filter.MinColumns = prop.Value.GetInt32();
                    break;
                case "maxColumns":
                    filter.MaxColumns = prop.Value.GetInt32();
                    break;
            }
        }

        return filter;
    }

    public bool Matches(TableSchema table)
    {
        if (!MatchesName(table.TableName)) return false;
        if (MinColumns.HasValue && table.Columns.Count < MinColumns.Value) return false;
        if (MaxColumns.HasValue && table.Columns.Count > MaxColumns.Value) return false;
        return true;
    }

    public bool MatchesName(string objectName)
    {
        if (!string.IsNullOrEmpty(IncludeTableRegex) &&
            !Regex.IsMatch(objectName, IncludeTableRegex, RegexOptions.IgnoreCase))
            return false;
        if (!string.IsNullOrEmpty(ExcludeTableRegex) &&
            Regex.IsMatch(objectName, ExcludeTableRegex, RegexOptions.IgnoreCase))
            return false;
        return true;
    }
}
