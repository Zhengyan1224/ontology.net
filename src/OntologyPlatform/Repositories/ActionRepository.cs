using System.Text.Json;
using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.Services;

namespace OntologyPlatform.Repositories;

public class ActionRepository
{
    private readonly Neo4jService _neo4j;

    public ActionRepository(Neo4jService neo4j)
    {
        _neo4j = neo4j;
    }

    public async Task<List<BusinessAction>> GetAllAsync(string? filter = null)
    {
        var cypher = """
            MATCH (a:Action)
            WHERE a.status = 'active'
            """ + (filter != null ? " AND (toLower(a.name) CONTAINS toLower($filter) OR toLower(a.description) CONTAINS toLower($filter))" : "") + """
            RETURN a
            ORDER BY a.name
            """;
        var records = await _neo4j.ReadAsync(cypher, filter != null ? new { filter } : null);
        return records.Select(r => MapToAction(r["a"].As<INode>())).ToList();
    }

    public async Task<BusinessAction?> GetByNameAsync(string name)
    {
        var cypher = "MATCH (a:Action {name: $name}) RETURN a";
        var records = await _neo4j.ReadAsync(cypher, new { name });
        if (records.Count == 0) return null;
        return MapToAction(records[0]["a"].As<INode>());
    }

    public async Task CreateAsync(BusinessAction action)
    {
        var cypher = """
            CREATE (a:Action {
                name: $name,
                label: $label,
                description: $description,
                inputParams: $inputParams,
                connectionType: $connectionType,
                callbackUrl: $callbackUrl,
                status: $status,
                createdAt: $createdAt
            })
            RETURN a
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            action.Name,
            action.Label,
            action.Description,
            inputParams = JsonSerializer.Serialize(action.InputParams),
            action.ConnectionType,
            action.CallbackUrl,
            action.Status,
            action.CreatedAt
        });
    }

    public async Task UpdateAsync(string name, BusinessAction action)
    {
        var cypher = """
            MATCH (a:Action {name: $name})
            SET a.label = $label,
                a.description = $description,
                a.inputParams = $inputParams,
                a.connectionType = $connectionType,
                a.callbackUrl = $callbackUrl,
                a.status = $status
            RETURN a
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            name,
            action.Label,
            action.Description,
            inputParams = JsonSerializer.Serialize(action.InputParams),
            action.ConnectionType,
            action.CallbackUrl,
            action.Status
        });
    }

    public async Task SoftDeleteAsync(string name)
    {
        var cypher = "MATCH (a:Action {name: $name}) SET a.status = 'deprecated'";
        await _neo4j.WriteAsync(cypher, new { name });
    }

    private static BusinessAction MapToAction(INode node)
    {
        var props = node.Properties;
        return new BusinessAction
        {
            Name = props["name"].As<string>(),
            Label = props.GetValueOrDefault("label")?.As<string>() ?? "",
            Description = props.GetValueOrDefault("description")?.As<string>() ?? "",
            InputParams = DeserializeParams(props.GetValueOrDefault("inputParams")),
            ConnectionType = props.GetValueOrDefault("connectionType")?.As<string>() ?? "http_callback",
            CallbackUrl = props.GetValueOrDefault("callbackUrl")?.As<string>(),
            Status = props.GetValueOrDefault("status")?.As<string>() ?? "active",
            CreatedAt = ReadDateTime(props.GetValueOrDefault("createdAt"))
        };
    }

    private static List<ActionParam> DeserializeParams(object? value)
    {
        if (value == null) return [];
        var str = value.As<string>();
        if (string.IsNullOrEmpty(str)) return [];
        try { return JsonSerializer.Deserialize<List<ActionParam>>(str) ?? []; }
        catch { return []; }
    }

    private static DateTime ReadDateTime(object? value)
    {
        if (value == null) return DateTime.UtcNow;
        if (value is ZonedDateTime zdt) return zdt.UtcDateTime;
        if (value is DateTime dt) return dt;
        return DateTime.UtcNow;
    }
}
