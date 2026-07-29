using System.Text.Json;
using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.Repositories;

namespace OntologyPlatform.Services;

public class VersionService
{
    private readonly Neo4jService _neo4j;
    private readonly EntityTypeRepository _entityTypeRepo;
    private readonly RelationshipRepository _relationshipRepo;
    private readonly RuleRepository _ruleRepo;

    public VersionService(
        Neo4jService neo4j,
        EntityTypeRepository entityTypeRepo,
        RelationshipRepository relationshipRepo,
        RuleRepository ruleRepo)
    {
        _neo4j = neo4j;
        _entityTypeRepo = entityTypeRepo;
        _relationshipRepo = relationshipRepo;
        _ruleRepo = ruleRepo;
    }

    public async Task<List<OntologyVersion>> GetAllVersionsAsync()
    {
        var cypher = """
            MATCH (v:OntologyVersion)
            RETURN v
            ORDER BY v.createdAt DESC
            """;
        var records = await _neo4j.ReadAsync(cypher);
        return records.Select(r =>
        {
            var node = r["v"].As<Neo4j.Driver.INode>();
            var props = node.Properties;
            return new OntologyVersion
            {
                VersionTag = props["versionTag"].As<string>(),
                Description = props.GetValueOrDefault("description")?.As<string>() ?? "",
                CreatedAt = props.GetValueOrDefault("createdAt")?.As<DateTime>() ?? DateTime.UtcNow
            };
        }).ToList();
    }

    public async Task<OntologyVersion> CreateSnapshotAsync(string description)
    {
        var entities = await _entityTypeRepo.GetAllAsync();
        var relationships = await _relationshipRepo.GetAllAsync();
        var rules = await _ruleRepo.GetAllAsync();

        var snapshot = new
        {
            entities,
            relationships,
            rules
        };

        var versionTag = $"v{DateTime.UtcNow:yyyyMMddHHmmss}";
        var snapshotJson = JsonSerializer.Serialize(snapshot);

        var cypher = """
            CREATE (v:OntologyVersion {
                versionTag: $versionTag,
                description: $description,
                snapshotJson: $snapshotJson,
                createdAt: $createdAt
            })
            RETURN v
            """;
        await _neo4j.WriteAsync(cypher, new
        {
            versionTag,
            description,
            snapshotJson,
            createdAt = DateTime.UtcNow
        });

        return new OntologyVersion
        {
            VersionTag = versionTag,
            Description = description,
            SnapshotJson = snapshotJson,
            CreatedAt = DateTime.UtcNow
        };
    }

    public async Task RollbackAsync(string versionTag)
    {
        var cypher = """
            MATCH (v:OntologyVersion {versionTag: $versionTag})
            RETURN v.snapshotJson AS snapshotJson
            """;
        var records = await _neo4j.ReadAsync(cypher, new { versionTag });
        if (records.Count == 0)
            throw new InvalidOperationException($"Version {versionTag} not found");

        var snapshotJson = records[0]["snapshotJson"].As<string>();
        var snapshot = JsonSerializer.Deserialize<OntologySnapshot>(snapshotJson)
                       ?? throw new InvalidOperationException("Invalid snapshot");

        var deleteCypher = """
            MATCH (n)
            WHERE n:EntityType OR n:Relationship OR n:BusinessRule
            DETACH DELETE n
            """;
        await _neo4j.WriteAsync(deleteCypher);

        foreach (var entity in snapshot.Entities)
            await _entityTypeRepo.CreateAsync(entity);
        foreach (var relationship in snapshot.Relationships)
            await _relationshipRepo.CreateAsync(relationship);
        foreach (var rule in snapshot.Rules)
            await _ruleRepo.CreateAsync(rule);
    }

    private class OntologySnapshot
    {
        public List<EntityType> Entities { get; set; } = [];
        public List<Relationship> Relationships { get; set; } = [];
        public List<BusinessRule> Rules { get; set; } = [];
    }
}
