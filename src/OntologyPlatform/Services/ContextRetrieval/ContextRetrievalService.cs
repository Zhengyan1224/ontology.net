using System.Text.Json;
using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services.LLM;

namespace OntologyPlatform.Services.ContextRetrieval;

public class ContextRetrievalService
{
    private readonly ILlmService _llm;
    private readonly EntityTypeRepository _entityTypeRepo;
    private readonly RelationshipRepository _relationshipRepo;
    private readonly RuleRepository _ruleRepo;
    private readonly Neo4jService _neo4j;

    public ContextRetrievalService(
        ILlmService llm,
        EntityTypeRepository entityTypeRepo,
        RelationshipRepository relationshipRepo,
        RuleRepository ruleRepo,
        Neo4jService neo4j)
    {
        _llm = llm;
        _entityTypeRepo = entityTypeRepo;
        _relationshipRepo = relationshipRepo;
        _ruleRepo = ruleRepo;
        _neo4j = neo4j;
    }

    public async Task<OntologyContext> RetrieveContextAsync(string question, int maxEntities = 20)
    {
        var context = new OntologyContext();

        var entryPoints = await FindEntryPointsAsync(question);
        context.EntryPoints = entryPoints;

        foreach (var entry in entryPoints.Take(maxEntities))
        {
            var entity = await _entityTypeRepo.GetByNameAsync(entry);
            if (entity != null)
            {
                context.Entities.Add(entity);
                if (context.Entities.Count >= maxEntities) break;
                var related = await ExpandGraphAsync(entity.Name);
                var remaining = maxEntities - context.Entities.Count;
                context.Entities.AddRange(related.Where(r => !context.Entities.Any(e => e.Name == r.Name)).Take(remaining));
                var rules = await _ruleRepo.GetAllAsync(entity.Name);
                context.Rules.AddRange(rules.Where(r => !context.Rules.Any(x => x.Name == r.Name)));
            }
        }

        var allRelationships = await _relationshipRepo.GetAllAsync();
        var entityNames = context.Entities.Select(e => e.Name).ToHashSet();
        context.Relationships = allRelationships
            .Where(r => entityNames.Contains(r.SourceEntityType) || entityNames.Contains(r.TargetEntityType))
            .ToList();

        return context;
    }

    private async Task<List<string>> FindEntryPointsAsync(string question)
    {
        var cypher = """
            MATCH (e:EntityType)
            WHERE e.status = 'active'
            RETURN e.name AS name, e.description AS description
            """;
        var records = await _neo4j.ReadAsync(cypher);
        var candidates = records.Select(r => new
        {
            Name = r["name"].As<string>(),
            Description = r["description"].As<string>()
        }).ToList();

        if (candidates.Count == 0) return [];

        var prompt = $"""
            Given the user question, find the most relevant entity types from the ontology.
            Return only the entity type names as a JSON array.

            User question: {question}

            Available entity types:
            {string.Join("\n", candidates.Select(c => $"- {c.Name}: {c.Description}"))}
            """;

        var result = await _llm.ChatStructuredAsync<List<string>>(
            "You are an ontology query analyzer. Return only entity type names relevant to the question.",
            prompt);

        return result?.Where(r => candidates.Any(c => c.Name == r)).Take(3).ToList() ?? [];
    }

    private async Task<List<EntityType>> ExpandGraphAsync(string entityName, int maxDepth = 2)
    {
        var entities = new List<EntityType>();
        var visited = new HashSet<string> { entityName };

        for (int depth = 0; depth < maxDepth; depth++)
        {
            var currentBatch = entities.Count > 0
                ? entities.Where(e => !visited.Contains(e.Name)).Select(e => e.Name).ToList()
                : [entityName];

            if (currentBatch.Count == 0) break;

            var cypher = $"""
                MATCH (e:EntityType)-[:RELATES_TO]->(related:EntityType)
                WHERE e.name IN $names AND related.status = 'active'
                RETURN DISTINCT related.name AS name
                """;
            var records = await _neo4j.ReadAsync(cypher, new { names = currentBatch });
            var newNames = records
                .Select(r => r["name"].As<string>())
                .Where(n => !visited.Contains(n))
                .ToList();

            foreach (var name in newNames)
            {
                visited.Add(name);
                var entity = await _entityTypeRepo.GetByNameAsync(name);
                if (entity != null) entities.Add(entity);
            }

            if (newNames.Count == 0) break;
        }

        return entities;
    }
}

public class OntologyContext
{
    public List<string> EntryPoints { get; set; } = [];
    public List<EntityType> Entities { get; set; } = [];
    public List<Relationship> Relationships { get; set; } = [];
    public List<BusinessRule> Rules { get; set; } = [];
}

public class RuleMatchResult
{
    public string RuleName { get; set; } = string.Empty;
    public bool Matched { get; set; }
    public double Specificity { get; set; }
}

public class ReasoningInput
{
    public string Question { get; set; } = string.Empty;
    public OntologyContext Context { get; set; } = new();
    public Dictionary<string, object?>? InstanceData { get; set; }
}
