using System.Text.Json;
using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.Services;

namespace OntologyPlatform.Repositories;

public class InstanceRepository
{
    private readonly Neo4jService _neo4j;

    public InstanceRepository(Neo4jService neo4j)
    {
        _neo4j = neo4j;
    }

    public virtual async Task<List<Dictionary<string, object?>>> GetAllAsync(string type, Dictionary<string, object?>? filter = null)
    {
        var label = SanitizeLabel(type);
        var whereClause = "";
        if (filter != null && filter.Count > 0)
        {
            var conditions = filter.Select((kv, i) =>
            {
                var key = $"filter{i}_{kv.Key}";
                return $"i.{kv.Key} = ${key}";
            });
            whereClause = " WHERE " + string.Join(" AND ", conditions);
        }

        var cypher = $"""
            MATCH (i:{label})
            {whereClause}
            RETURN i
            LIMIT 100
            """;

        var parameters = new Dictionary<string, object> { ["type"] = type };
        if (filter != null)
        {
            var idx = 0;
            foreach (var kv in filter)
            {
                parameters[$"filter{idx}_{kv.Key}"] = kv.Value ?? "";
                idx++;
            }
        }

        var records = await _neo4j.ReadAsync(cypher, parameters);
        return records.Select(r =>
        {
            var node = r["i"].As<INode>();
            return node.Properties.ToDictionary(kv => kv.Key, kv => kv.Value switch
            {
                null => null,
                var v => v as object
            });
        }).ToList();
    }

    public virtual async Task<Dictionary<string, object?>?> GetByIdAsync(string type, string id)
    {
        var label = SanitizeLabel(type);
        var cypher = $$"""
            MATCH (i:{{label}} {id: $id})
            RETURN i
            """;
        var records = await _neo4j.ReadAsync(cypher, new { id });
        if (records.Count == 0) return null;
        var node = records[0]["i"].As<INode>();
        return node.Properties.ToDictionary(kv => kv.Key, kv => kv.Value as object);
    }

    public virtual async Task CreateAsync(string type, Dictionary<string, object?> properties)
    {
        var label = SanitizeLabel(type);
        var props = properties.ToDictionary(kv => kv.Key, kv => kv.Value ?? "");
        var keys = string.Join(", ", props.Keys.Select(k => $"{k}: ${k}"));
        var cypher = $$"""
            CREATE (i:{{label}} { {{keys}} })
            RETURN i
            """;
        await _neo4j.WriteAsync(cypher, props);
    }

    public async Task UpdateAsync(string type, string id, Dictionary<string, object?> properties)
    {
        var label = SanitizeLabel(type);
        var sets = string.Join(", ", properties.Keys.Select(k => $"i.{k} = ${k}"));
        var cypher = $$"""
            MATCH (i:{{label}} {id: $id})
            SET {{sets}}
            RETURN i
            """;
        var parameters = new Dictionary<string, object> { ["id"] = id };
        foreach (var kv in properties)
            parameters[kv.Key] = kv.Value ?? "";
        await _neo4j.WriteAsync(cypher, parameters);
    }

    private static string SanitizeLabel(string label)
    {
        return label.Replace(" ", "_").Replace("-", "_");
    }
}
