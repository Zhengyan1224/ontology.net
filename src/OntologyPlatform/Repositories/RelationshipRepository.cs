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

    public virtual async Task<List<Relationship>> GetAllAsync(string? filter = null, string? dataGroup = null)
    {
        var where = "r.status = 'active'";
        if (filter != null) where += " AND r.name CONTAINS $filter";
        if (dataGroup != null) where += " AND r.dataGroup = $dataGroup";
        var cypher = $"MATCH (r:Relationship)\nWHERE {where}\nRETURN r\nORDER BY r.name\n";
        var records = await _neo4j.ReadAsync(cypher, filter != null ? (dataGroup != null ? new { filter, dataGroup } : new { filter }) : (dataGroup != null ? new { dataGroup } : null));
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

    public virtual async Task CreateAsync(Relationship relationship, string? dataGroup = null)
    {
        var cypher = """
            CREATE (r:Relationship {
                name: $name,
                description: $description,
                sourceEntityType: $sourceEntityType,
                targetEntityType: $targetEntityType,
                sourceLabel: $sourceLabel,
                targetLabel: $targetLabel,
                dataGroup: $dataGroup,
                status: $status,
                createdAt: $createdAt
            })
            RETURN r
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            name = relationship.Name,
            description = relationship.Description,
            sourceEntityType = relationship.SourceEntityType,
            targetEntityType = relationship.TargetEntityType,
            sourceLabel = relationship.SourceLabel,
            targetLabel = relationship.TargetLabel,
            dataGroup,
            status = relationship.Status,
            createdAt = relationship.CreatedAt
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

    public async Task DeleteByGroupAsync(string dataGroup)
    {
        var cypher = """
            MATCH (r:Relationship {dataGroup: $dataGroup})
            DELETE r
            """;
        await _neo4j.WriteAsync(cypher, new { dataGroup });
    }

    public async Task UpdateAsync(string name, Relationship relationship)
    {
        var cypher = """
            MATCH (r:Relationship {name: $name})
            SET r.description = $description,
                r.sourceEntityType = $sourceEntityType,
                r.targetEntityType = $targetEntityType,
                r.sourceLabel = $sourceLabel,
                r.targetLabel = $targetLabel,
                r.updatedAt = $updatedAt
            RETURN r
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            name,
            description = relationship.Description,
            sourceEntityType = relationship.SourceEntityType,
            targetEntityType = relationship.TargetEntityType,
            sourceLabel = relationship.SourceLabel,
            targetLabel = relationship.TargetLabel,
            updatedAt = DateTime.UtcNow
        });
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
            DataGroup = props.GetValueOrDefault("dataGroup")?.As<string>(),
            Status = props.GetValueOrDefault("status")?.As<string>() ?? "active",
            CreatedAt = ReadDateTime(props.GetValueOrDefault("createdAt"))
        };
    }

    private static DateTime ReadDateTime(object? value)
    {
        if (value == null) return DateTime.UtcNow;
        if (value is ZonedDateTime zdt) return zdt.UtcDateTime;
        if (value is DateTime dt) return dt;
        return DateTime.UtcNow;
    }
}
