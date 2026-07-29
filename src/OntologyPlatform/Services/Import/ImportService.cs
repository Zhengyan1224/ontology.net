using OntologyPlatform.Models;
using OntologyPlatform.Repositories;

namespace OntologyPlatform.Services.Import;

public class ImportService
{
    private readonly EntityTypeRepository _entityTypes;
    private readonly RelationshipRepository _relationships;
    private readonly RuleRepository _rules;
    private readonly InstanceRepository _instances;

    public ImportService(EntityTypeRepository entityTypes, RelationshipRepository relationships, RuleRepository rules, InstanceRepository instances)
    {
        _entityTypes = entityTypes;
        _relationships = relationships;
        _rules = rules;
        _instances = instances;
    }

    public async Task<ImportResult> ImportEntityTypesAsync(List<EntityType> items)
    {
        int created = 0, skipped = 0;
        foreach (var item in items)
        {
            var existing = await _entityTypes.GetByNameAsync(item.Name);
            if (existing != null) { skipped++; continue; }
            item.CreatedAt = DateTime.UtcNow;
            item.UpdatedAt = DateTime.UtcNow;
            await _entityTypes.CreateAsync(item);
            created++;
        }
        return new ImportResult { Created = created, Skipped = skipped };
    }

    public async Task<ImportResult> ImportRelationshipsAsync(List<Relationship> items)
    {
        int created = 0, skipped = 0;
        foreach (var item in items)
        {
            var existing = await _relationships.GetByNameAsync(item.Name);
            if (existing != null) { skipped++; continue; }
            item.CreatedAt = DateTime.UtcNow;
            await _relationships.CreateAsync(item);
            created++;
        }
        return new ImportResult { Created = created, Skipped = skipped };
    }

    public async Task<ImportResult> ImportRulesAsync(List<BusinessRule> items)
    {
        int created = 0, skipped = 0;
        foreach (var item in items)
        {
            var existing = await _rules.GetByNameAsync(item.Name);
            if (existing != null) { skipped++; continue; }
            item.CreatedAt = DateTime.UtcNow;
            item.UpdatedAt = DateTime.UtcNow;
            await _rules.CreateAsync(item);
            created++;
        }
        return new ImportResult { Created = created, Skipped = skipped };
    }

    public async Task<ImportResult> ImportEntitiesAsync(string type, List<Dictionary<string, object?>> items)
    {
        int created = 0, skipped = 0;
        foreach (var item in items)
        {
            var id = item.GetValueOrDefault("id")?.ToString();
            if (string.IsNullOrEmpty(id)) { skipped++; continue; }
            var existing = await _instances.GetByIdAsync(type, id);
            if (existing != null) { skipped++; continue; }
            await _instances.CreateAsync(type, item);
            created++;
        }
        return new ImportResult { Created = created, Skipped = skipped };
    }
}

public class ImportResult
{
    public int Created { get; set; }
    public int Skipped { get; set; }
}
