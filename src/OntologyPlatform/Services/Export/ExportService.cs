using OntologyPlatform.Models;
using OntologyPlatform.Repositories;

namespace OntologyPlatform.Services.Export;

public class ExportService
{
    private readonly EntityTypeRepository _entityTypes;
    private readonly RelationshipRepository _relationships;
    private readonly RuleRepository _rules;
    private readonly InstanceRepository _instances;

    public ExportService(EntityTypeRepository entityTypes, RelationshipRepository relationships, RuleRepository rules, InstanceRepository instances)
    {
        _entityTypes = entityTypes;
        _relationships = relationships;
        _rules = rules;
        _instances = instances;
    }

    public async Task<List<EntityType>> ExportEntityTypesAsync() =>
        await _entityTypes.GetAllAsync();

    public async Task<List<Relationship>> ExportRelationshipsAsync() =>
        await _relationships.GetAllAsync();

    public async Task<List<BusinessRule>> ExportRulesAsync() =>
        await _rules.GetAllAsync();

    public async Task<List<Dictionary<string, object?>>> ExportEntitiesAsync()
    {
        var types = await _entityTypes.GetAllAsync();
        var all = new List<Dictionary<string, object?>>();
        foreach (var t in types)
        {
            var items = await _instances.GetAllAsync(t.Name);
            all.AddRange(items);
        }
        return all;
    }
}
