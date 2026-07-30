using System.Text.Json;
using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.Services;

namespace OntologyPlatform.Repositories;

public class RuleRepository
{
    private readonly Neo4jService _neo4j;

    public RuleRepository(Neo4jService neo4j)
    {
        _neo4j = neo4j;
    }

    public virtual async Task<List<BusinessRule>> GetAllAsync(string? entityType = null)
    {
        var cypher = """
            MATCH (r:BusinessRule)
            """ + (entityType != null ? """
            MATCH (r)-[:APPLIES_TO]->(e:EntityType {name: $entityType})
            """ : "") + """
            RETURN r
            ORDER BY r.priority
            """;
        var records = await _neo4j.ReadAsync(cypher, entityType != null ? new { entityType } : null);
        return records.Select(MapToBusinessRule).ToList();
    }

    public virtual async Task<BusinessRule?> GetByNameAsync(string name)
    {
        var cypher = """
            MATCH (r:BusinessRule {name: $name})
            OPTIONAL MATCH (r)-[:APPLIES_TO]->(e:EntityType)
            RETURN r, collect(e.name) AS entityTypes
            """;
        var records = await _neo4j.ReadAsync(cypher, new { name });
        if (records.Count == 0) return null;
        var rule = MapToBusinessRule(records[0]);
        rule.AppliesToEntityTypes = records[0]["entityTypes"].As<List<string>>().Where(s => s != null).ToList();
        return rule;
    }

    public virtual async Task CreateAsync(BusinessRule rule)
    {
        var cypher = """
            CREATE (r:BusinessRule {
                name: $name,
                conditionNl: $conditionNl,
                conditionStructured: $conditionStructured,
                actionNl: $actionNl,
                actionStructured: $actionStructured,
                priority: $priority,
                state: $state,
                createdAt: $createdAt,
                updatedAt: $updatedAt
            })
            RETURN r
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            rule.Name,
            rule.ConditionNl,
            conditionStructured = rule.ConditionStructured?.GetRawText(),
            rule.ActionNl,
            actionStructured = rule.ActionStructured?.GetRawText(),
            rule.Priority,
            rule.State,
            rule.CreatedAt,
            rule.UpdatedAt
        });

        foreach (var entityType in rule.AppliesToEntityTypes)
        {
            var relCypher = """
                MATCH (r:BusinessRule {name: $ruleName})
                MATCH (e:EntityType {name: $entityType})
                MERGE (r)-[:APPLIES_TO]->(e)
                """;
            await _neo4j.WriteAsync(relCypher, new { ruleName = rule.Name, entityType });
        }
    }

    public async Task UpdateAsync(string name, BusinessRule rule)
    {
        var cypher = """
            MATCH (r:BusinessRule {name: $name})
            SET r.conditionNl = $conditionNl,
                r.conditionStructured = $conditionStructured,
                r.actionNl = $actionNl,
                r.actionStructured = $actionStructured,
                r.priority = $priority,
                r.state = $state,
                r.updatedAt = $updatedAt
            RETURN r
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            name,
            rule.ConditionNl,
            conditionStructured = rule.ConditionStructured?.GetRawText(),
            rule.ActionNl,
            actionStructured = rule.ActionStructured?.GetRawText(),
            rule.Priority,
            rule.State,
            rule.UpdatedAt
        });
    }

    public async Task DeleteAsync(string name)
    {
        var cypher = """
            MATCH (r:BusinessRule {name: $name})
            OPTIONAL MATCH (r)-[rel]-()
            DELETE rel, r
            """;
        await _neo4j.WriteAsync(cypher, new { name });
    }

    private static BusinessRule MapToBusinessRule(IRecord record)
    {
        var node = record["r"].As<INode>();
        var props = node.Properties;
        return new BusinessRule
        {
            Name = props["name"].As<string>(),
            ConditionNl = props.GetValueOrDefault("conditionNl")?.As<string>() ?? "",
            ConditionStructured = ParseJsonElement(props.GetValueOrDefault("conditionStructured")),
            ActionNl = props.GetValueOrDefault("actionNl")?.As<string>() ?? "",
            ActionStructured = ParseJsonElement(props.GetValueOrDefault("actionStructured")),
            Priority = props.GetValueOrDefault("priority")?.As<int>() ?? 100,
            State = props.GetValueOrDefault("state")?.As<string>() ?? "draft",
            CreatedAt = ReadDateTime(props.GetValueOrDefault("createdAt")),
            UpdatedAt = ReadDateTime(props.GetValueOrDefault("updatedAt"))
        };
    }

    private static DateTime ReadDateTime(object? value)
    {
        if (value == null) return DateTime.UtcNow;
        if (value is ZonedDateTime zdt) return zdt.UtcDateTime;
        if (value is DateTime dt) return dt;
        return DateTime.UtcNow;
    }

    private static JsonElement? ParseJsonElement(object? value)
    {
        if (value == null) return null;
        var str = value.As<string>();
        if (string.IsNullOrEmpty(str)) return null;
        try { return JsonSerializer.Deserialize<JsonElement>(str); }
        catch { return null; }
    }
}
