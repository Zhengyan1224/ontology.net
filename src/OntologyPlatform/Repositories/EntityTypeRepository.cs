using System.Text.Json;
using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.Services;

namespace OntologyPlatform.Repositories;

public class EntityTypeRepository
{
    private readonly Neo4jService _neo4j;

    public EntityTypeRepository(Neo4jService neo4j)
    {
        _neo4j = neo4j;
    }

    public virtual async Task<List<EntityType>> GetAllAsync(string? filter = null)
    {
        var cypher = """
            MATCH (e:EntityType)
            WHERE e.status = 'active'
            """ + (filter != null ? " AND (e.name CONTAINS $filter OR e.description CONTAINS $filter)" : "") + """
            RETURN e
            ORDER BY e.name
            """;
        var records = await _neo4j.ReadAsync(cypher, filter != null ? new { filter } : null);
        return records.Select(r => MapToEntityType(r, "e")).ToList();
    }

    public virtual async Task<EntityType?> GetByNameAsync(string name)
    {
        var cypher = """
            MATCH (e:EntityType {name: $name})
            OPTIONAL MATCH (e)-[:RELATES_TO]->(related:EntityType)
            OPTIONAL MATCH (e)<-[:APPLIES_TO]-(rule:BusinessRule)
            RETURN e,
                   collect(DISTINCT related.name) AS relatedNames,
                   collect(DISTINCT rule.name) AS ruleNames
            """;
        var records = await _neo4j.ReadAsync(cypher, new { name });
        if (records.Count == 0) return null;
        var record = records[0];
        var entity = MapToEntityType(record, "e");
        entity.RelatedEntityTypes = record["relatedNames"].As<List<string>>().Where(s => s != null).ToList();
        entity.Rules = record["ruleNames"].As<List<string>>().Where(s => s != null).ToList();
        return entity;
    }

    public virtual async Task CreateAsync(EntityType entity)
    {
        var cypher = """
            CREATE (e:EntityType {
                name: $name,
                description: $description,
                domain: $domain,
                attributes: $attributes,
                parentEntityType: $parentEntityType,
                status: $status,
                createdAt: $createdAt,
                updatedAt: $updatedAt
            })
            RETURN e
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            entity.Name,
            entity.Description,
            entity.Domain,
            attributes = JsonSerializer.Serialize(entity.Attributes),
            entity.ParentEntityType,
            entity.Status,
            entity.CreatedAt,
            entity.UpdatedAt
        });

        if (!string.IsNullOrEmpty(entity.ParentEntityType))
        {
            var parentCypher = """
                MATCH (e:EntityType {name: $name}), (p:EntityType {name: $parent})
                MERGE (e)-[:SUB_TYPE_OF]->(p)
                """;
            await _neo4j.WriteAsync(parentCypher, new { name = entity.Name, parent = entity.ParentEntityType });
        }
    }

    public async Task UpdateAsync(string name, EntityType entity)
    {
        var cypher = """
            MATCH (e:EntityType {name: $name})
            SET e.description = $description,
                e.domain = $domain,
                e.attributes = $attributes,
                e.parentEntityType = $parentEntityType,
                e.updatedAt = $updatedAt
            RETURN e
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            name,
            entity.Description,
            entity.Domain,
            attributes = JsonSerializer.Serialize(entity.Attributes),
            entity.ParentEntityType,
            entity.UpdatedAt
        });
    }

    public async Task DeleteAsync(string name)
    {
        var cypher = """
            MATCH (e:EntityType {name: $name})
            OPTIONAL MATCH (e)-[r]-()
            DELETE r, e
            """;
        await _neo4j.WriteAsync(cypher, new { name });
    }

    public async Task SoftDeleteAsync(string name)
    {
        var cypher = """
            MATCH (e:EntityType {name: $name})
            SET e.status = 'deprecated', e.updatedAt = $updatedAt
            """;
        await _neo4j.WriteAsync(cypher, new { name, updatedAt = DateTime.UtcNow });
    }

    private static EntityType MapToEntityType(IRecord record, string key = "e")
    {
        var node = record[key].As<INode>();
        var props = node.Properties;
        return new EntityType
        {
            Name = props["name"].As<string>(),
            Description = props.GetValueOrDefault("description")?.As<string>() ?? "",
            Domain = props.GetValueOrDefault("domain")?.As<string>(),
            Attributes = DeserializeAttributes(props.GetValueOrDefault("attributes")),
            ParentEntityType = props.GetValueOrDefault("parentEntityType")?.As<string>(),
            Status = props.GetValueOrDefault("status")?.As<string>() ?? "active",
            CreatedAt = props.GetValueOrDefault("createdAt")?.As<DateTime>() ?? DateTime.UtcNow,
            UpdatedAt = props.GetValueOrDefault("updatedAt")?.As<DateTime>() ?? DateTime.UtcNow
        };
    }

    private static List<EntityAttribute> DeserializeAttributes(object? value)
    {
        if (value == null) return [];
        var str = value.As<string>();
        if (string.IsNullOrEmpty(str)) return [];
        try { return JsonSerializer.Deserialize<List<EntityAttribute>>(str) ?? []; }
        catch { return []; }
    }
}
