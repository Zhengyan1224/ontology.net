using System.Text.Json;
using OntologyPlatform.Models;
using OntologyPlatform.Services.LLM;

namespace OntologyPlatform.Services.SemiAutoBuilder;

public class SemiAutoBuilderService
{
    private readonly ILlmService _llm;

    public SemiAutoBuilderService(ILlmService llm)
    {
        _llm = llm;
    }

    public async Task<List<EntitySuggestion>> SuggestEntitiesAsync(List<TableSchema> tables)
    {
        return await SuggestEntitiesAsync(tables, [], []);
    }

    public async Task<List<EntitySuggestion>> SuggestEntitiesAsync(
        List<TableSchema> tables, List<ViewSchema> views, List<ProcedureSchema> procedures)
    {
        var tablesJson = JsonSerializer.Serialize(tables);
        var viewsJson = JsonSerializer.Serialize(views);
        var proceduresJson = JsonSerializer.Serialize(procedures);
        var prompt = $$"""
            Analyze these database tables and suggest entity types for an ontology.
            Each table, view (marked view:), or custom query (marked query:) may represent an entity type.
            Consider:
            - The table/view name itself
            - Primary key patterns
            - Foreign key relationships (which suggest relationships between entities)
            - Column names and data types

            Tables:
            {{tablesJson}}

            Views:
            {{viewsJson}}

            Stored Procedures:
            {{proceduresJson}}

            Return JSON array:
            [
                {
                    "name": "EntityName",
                    "description": "Description of the entity",
                    "suggested_table": "table_name",
                    "confidence": 0.0-1.0,
                    "attributes": [
                        {"name": "column_name", "data_type": "string|int|decimal|datetime|bool"}
                    ]
                }
            ]
            """;

        var result = await _llm.ChatStructuredAsync<List<EntitySuggestion>>(
            "You are an ontology modeling assistant. Suggest entity types from database schemas.",
            prompt);

        return result ?? [];
    }

    public async Task<List<RelationshipSuggestion>> SuggestRelationshipsAsync(
        List<TableSchema> tables, List<EntitySuggestion> entities)
    {
        var prompt = $$"""
            Given these database tables and suggested entity types, suggest relationships between entities.
            Consider foreign keys and logical connections.

            Tables:
            {{JsonSerializer.Serialize(tables)}}

            Entities (use these exact names for source_entity and target_entity):
            {{JsonSerializer.Serialize(entities.Select(e => e.Name))}}

            Return JSON array. Each relationship MUST have non-empty source_entity and target_entity
            matching entity names from the list above:
            [
                {
                    "name": "relationship_name",
                    "source_entity": "ExactEntityName",
                    "target_entity": "ExactEntityName",
                    "description": "Description",
                    "confidence": 0.0-1.0
                }
            ]

            Example:
            [
                {
                    "name": "belongs_to",
                    "source_entity": "Product",
                    "target_entity": "Category",
                    "description": "Product belongs to a category",
                    "confidence": 0.95
                }
            ]
            """;

        var result = await _llm.ChatStructuredAsync<List<RelationshipSuggestion>>(
            "You are an ontology modeling assistant. Suggest relationships between entities.",
            prompt);

        return result ?? [];
    }

    public async Task<List<RuleSuggestion>> SuggestRulesAsync(
        string domain, List<EntitySuggestion> entities)
    {
        var prompt = $$"""
            For a {{domain}} business domain, suggest common business rules that could apply to these entities.
            Each rule should be in natural language format.

            Entities:
            {{JsonSerializer.Serialize(entities.Select(e => new { e.Name, e.Description }))}}

            Return JSON array:
            [
                {
                    "conditionNl": "When ... then ...",
                    "actionNl": "set ... to ...",
                    "appliesToEntity": "EntityName",
                    "confidence": 0.0-1.0
                }
            ]
            """;

        var result = await _llm.ChatStructuredAsync<List<RuleSuggestion>>(
            "You are a business rules expert. Suggest rules for ontology-based decision making.",
            prompt);

        return result ?? [];
    }

    public async Task<string> DetectDriftAsync(List<TableSchema> currentSchema, List<EntityType> currentOntology)
    {
        return await DetectDriftAsync(currentSchema, [], [], currentOntology);
    }

    public async Task<string> DetectDriftAsync(
        List<TableSchema> currentSchema, List<ViewSchema> currentViews, List<ProcedureSchema> currentProcedures,
        List<EntityType> currentOntology)
    {
        var prompt = $$"""
            Compare the current database schema with the existing ontology model.
            Identify differences that suggest concept drift.

            Current Database Schema:
            {{JsonSerializer.Serialize(currentSchema)}}

            Current Views:
            {{JsonSerializer.Serialize(currentViews)}}

            Current Stored Procedures:
            {{JsonSerializer.Serialize(currentProcedures)}}

            Current Ontology:
            {{JsonSerializer.Serialize(currentOntology.Select(e => new { e.Name, e.Description, e.Attributes }))}}

            Return a JSON object:
            {
                "driftDetected": true,
                "changes": [
                    {
                        "type": "new_table|new_column|new_view|view_definition_change|procedure_signature_change|missing_entity|missing_attribute|type_change",
                        "description": "What changed",
                        "suggestion": "Suggested action"
                    }
                ],
                "summary": "Overall summary"
            }
            """;

        var result = await _llm.ChatStructuredAsync<DriftResult>(
            "You are an ontology drift detection system.",
            prompt);

        return JsonSerializer.Serialize(result);
    }
}

public class EntitySuggestion
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SuggestedTable { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public List<EntityAttribute> Attributes { get; set; } = [];
}

public class RelationshipSuggestion
{
    public string Name { get; set; } = string.Empty;
    public string SourceEntity { get; set; } = string.Empty;
    public string TargetEntity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Confidence { get; set; }
}

public class RuleSuggestion
{
    public string ConditionNl { get; set; } = string.Empty;
    public string ActionNl { get; set; } = string.Empty;
    public string AppliesToEntity { get; set; } = string.Empty;
    public double Confidence { get; set; }
}

public class DriftResult
{
    public bool DriftDetected { get; set; }
    public List<DriftChange> Changes { get; set; } = [];
    public string Summary { get; set; } = string.Empty;
}

public class DriftChange
{
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Suggestion { get; set; } = string.Empty;
}
