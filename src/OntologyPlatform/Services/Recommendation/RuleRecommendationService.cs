using System.Text.Json;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services.LLM;

namespace OntologyPlatform.Services.Recommendation;

public class RuleRecommendationService
{
    private readonly ILlmService _llm;
    private readonly EntityTypeRepository _entityTypes;
    private readonly RelationshipRepository _relationships;
    private readonly RuleRepository _rules;

    public RuleRecommendationService(ILlmService llm, EntityTypeRepository entityTypes, RelationshipRepository relationships, RuleRepository rules)
    {
        _llm = llm;
        _entityTypes = entityTypes;
        _relationships = relationships;
        _rules = rules;
    }

    public async Task<List<Models.RecommendedRule>> RecommendAsync(string? hint = null)
    {
        var entityTypes = await _entityTypes.GetAllAsync();
        var relationships = await _relationships.GetAllAsync();
        var existingRules = await _rules.GetAllAsync();

        var context = new
        {
            entity_types = entityTypes.Select(e => new { e.Name, e.Description, e.Domain, e.Attributes }),
            relationships = relationships.Select(r => new { r.Name, r.Description, r.SourceEntityType, r.TargetEntityType }),
            existing_rules = existingRules.Select(r => new { r.Name, r.ConditionNl, r.ActionNl, r.Priority })
        };

        var contextJson = JsonSerializer.Serialize(context, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true });

        var systemPrompt = "You are a business rule recommendation engine. Given ontology context (entity types, relationships, existing rules), suggest new business rules that would improve the system. Respond with a JSON array only. Each item must have: name, description, condition, action, priority (1-10), explanation.";

        var userPrompt = $"Ontology context:\n{contextJson}\n\n";
        if (!string.IsNullOrEmpty(hint))
            userPrompt += $"Focus hint: {hint}\n\n";
        userPrompt += "Suggest 1-5 business rules as a JSON array:";

        var response = await _llm.ChatAsync(systemPrompt, userPrompt);

        return ParseResponse(response);
    }

    private static List<Models.RecommendedRule> ParseResponse(string raw)
    {
        var cleaned = raw.Trim();
        if (cleaned.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            var start = cleaned.IndexOf('\n') + 1;
            var end = cleaned.LastIndexOf("```", StringComparison.OrdinalIgnoreCase);
            if (end > start)
                cleaned = cleaned[start..end].Trim();
        }
        else if (cleaned.StartsWith("```", StringComparison.OrdinalIgnoreCase))
        {
            var start = cleaned.IndexOf('\n') + 1;
            var end = cleaned.LastIndexOf("```", StringComparison.OrdinalIgnoreCase);
            if (end > start)
                cleaned = cleaned[start..end].Trim();
        }

        try
        {
            return JsonSerializer.Deserialize<List<Models.RecommendedRule>>(cleaned, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
