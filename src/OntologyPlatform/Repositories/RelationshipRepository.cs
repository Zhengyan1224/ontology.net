using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.Services;

namespace OntologyPlatform.Repositories;

public class RelationshipRepository
{
    private readonly Neo4jService _neo4j;

    public RelationshipRepository(Neo4jService neo4j)
    {
        _neo4j = neo4j;
    }

    public virtual async Task<List<Relationship>> GetAllAsync(string? filter = null)
    {
        var cypher = """
            MATCH (r:Relationship)
            WHERE r.status = 'active'
            """ + (filter != null ? " AND r.name CONTAINS $filter" : "") + """
            RETURN r
            ORDER BY r.name
            """;
        var records = await _neo4j.ReadAsync(cypher, filter != null ? new { filter } : null);
        return records.Select(MapToRelationship).ToList();
    }

    public virtual async Task<Relationship?> GetByNameAsync(string name)
    {
        var cypher = """
            MATCH (r:Relationship {name: $name})
            RETURN r
            """;
        var records = await _neo4j.ReadAsync(cypher, new { name });
        if (records.Count == 0) return null;
        return MapToRelationship(records[0]);
    }

    public virtual async Task CreateAsync(Relationship relationship)
    {
        var cypher = """
            CREATE (r:Relationship {
                name: $name,
                description: $description,
                sourceEntityType: $sourceEntityType,
                targetEntityType: $targetEntityType,
                sourceLabel: $sourceLabel,
                targetLabel: $targetLabel,
                status: $status,
                createdAt: $createdAt
            })
            RETURN r
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            relationship.Name,
            relationship.Description,
            relationship.SourceEntityType,
            relationship.TargetEntityType,
            relationship.SourceLabel,
            relationship.TargetLabel,
            relationship.Status,
            relationship.CreatedAt
        });

        var edgeCypher = """
            MATCH (source:EntityType {name: $source}), (target:EntityType {name: $target})
            MERGE (source)-[:RELATES_TO {name: $name}]->(target)
            """;
        await _neo4j.WriteAsync(edgeCypher, new
        {
            source = relationship.SourceEntityType,
            target = relationship.TargetEntityType,
            name = relationship.Name
        });
    }

    public async Task DeleteAsync(string name)
    {
        var getCypher = """
            MATCH (r:Relationship {name: $name})
            RETURN r.sourceEntityType AS source, r.targetEntityType AS target
            """;
        var records = await _neo4j.ReadAsync(getCypher, new { name });
        if (records.Count > 0)
        {
            var source = records[0]["source"].As<string>();
            var target = records[0]["target"].As<string>();
            var edgeCypher = """
                MATCH (source:EntityType {name: $source})-[rel:RELATES_TO {name: $relName}]->(target:EntityType {name: $target})
                DELETE rel
                """;
            await _neo4j.WriteAsync(edgeCypher, new { source, relName = name, target });
        }

        var nodeCypher = """
            MATCH (r:Relationship {name: $name})
            DELETE r
            """;
        await _neo4j.WriteAsync(nodeCypher, new { name });
    }

    private static Relationship MapToRelationship(IRecord record)
    {
        var node = record["r"].As<INode>();
        var props = node.Properties;
        return new Relationship
        {
            Name = props["name"].As<string>(),
            Description = props.GetValueOrDefault("description")?.As<string>() ?? "",
            SourceEntityType = props["sourceEntityType"].As<string>(),
            TargetEntityType = props["targetEntityType"].As<string>(),
            SourceLabel = props.GetValueOrDefault("sourceLabel")?.As<string>(),
            TargetLabel = props.GetValueOrDefault("targetLabel")?.As<string>(),
            Status = props.GetValueOrDefault("status")?.As<string>() ?? "active",
            CreatedAt = props.GetValueOrDefault("createdAt")?.As<DateTime>() ?? DateTime.UtcNow
        };
    }
}
