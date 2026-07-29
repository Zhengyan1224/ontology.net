using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;
using OntologyPlatform.Models;
using OntologyPlatform.Models.McpTools;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services;
using OntologyPlatform.Services.ContextRetrieval;
using OntologyPlatform.Services.Events;
using OntologyPlatform.Services.Reasoning;
using OntologyPlatform.Services.Trace;
using OntologyPlatform.Services.Versioning;
using OntologyPlatform.SchemaScanner;
using OntologyPlatform;

namespace OntologyPlatform.MCP;

public class McpToolService
{
    private readonly EntityTypeRepository _entityTypes;
    private readonly RelationshipRepository _relationships;
    private readonly RuleRepository _rules;
    private readonly InstanceRepository _instances;
    private readonly ReasoningService _reasoning;
    private readonly AuditService _audit;
    private readonly ContextRetrievalService _contextRetrieval;
    private readonly NotificationService _notifications;
    private readonly VersionDiffService _versionDiff;
    private readonly TraceService _trace;
    private readonly BatchReasoningService _batchReasoning;
    private readonly DomainEventBus _eventBus;

    public McpToolService(
        EntityTypeRepository entityTypes,
        RelationshipRepository relationships,
        RuleRepository rules,
        InstanceRepository instances,
        ReasoningService reasoning,
        AuditService audit,
        ContextRetrievalService contextRetrieval,
        NotificationService notifications,
        VersionDiffService versionDiff,
        TraceService trace,
        BatchReasoningService batchReasoning,
        DomainEventBus eventBus)
    {
        _entityTypes = entityTypes;
        _relationships = relationships;
        _rules = rules;
        _instances = instances;
        _reasoning = reasoning;
        _audit = audit;
        _contextRetrieval = contextRetrieval;
        _notifications = notifications;
        _versionDiff = versionDiff;
        _trace = trace;
        _batchReasoning = batchReasoning;
        _eventBus = eventBus;
    }

    [McpServerTool(Name = "ontology_get_entities", Title = "List entity types", ReadOnly = true)]
    [Description("Get a list of entity types, optionally filtered by name or description")]
    public async Task<string> GetEntitiesAsync(
        [Description("Optional search filter")] string? filter = null)
    {
        var entities = await _entityTypes.GetAllAsync(filter);
        var arr = new JsonArray();
        foreach (var e in entities)
        {
            arr.Add(new JsonObject
            {
                ["name"] = e.Name,
                ["description"] = e.Description,
                ["attribute_count"] = e.Attributes.Count,
                ["relationship_count"] = e.RelatedEntityTypes.Count
            });
        }
        return JsonSerializer.Serialize(arr);
    }

    [McpServerTool(Name = "ontology_get_entity", Title = "Get entity type details", ReadOnly = true)]
    [Description("Get detailed information about a single entity type, including attributes, relationships, and rules")]
    public async Task<string> GetEntityAsync(
        [Description("Entity type name (required)")] string name)
    {
        var entity = await _entityTypes.GetByNameAsync(name);
        if (entity == null)
            return JsonSerializer.Serialize(new McpError { Message = $"Entity type '{name}' not found" }, AppJsonSerializerContext.Default.McpError);
        return JsonSerializer.Serialize(new JsonObject
        {
            ["name"] = entity.Name,
            ["description"] = entity.Description,
            ["attributes"] = JsonSerializer.SerializeToNode(entity.Attributes, AppJsonSerializerContext.Default.ListEntityAttribute),
            ["relationships"] = JsonSerializer.SerializeToNode(entity.RelatedEntityTypes),
            ["rules"] = JsonSerializer.SerializeToNode(entity.Rules),
            ["status"] = entity.Status
        });
    }

    [McpServerTool(Name = "ontology_get_relationships", Title = "List relationship types", ReadOnly = true)]
    [Description("Get a list of relationship types, optionally filtered")]
    public async Task<string> GetRelationshipsAsync(
        [Description("Optional search filter")] string? filter = null)
    {
        var rels = await _relationships.GetAllAsync(filter);
        var arr = new JsonArray();
        foreach (var r in rels)
        {
            arr.Add(new JsonObject
            {
                ["name"] = r.Name,
                ["source_entity"] = r.SourceEntityType,
                ["target_entity"] = r.TargetEntityType,
                ["description"] = r.Description
            });
        }
        return JsonSerializer.Serialize(arr);
    }

    [McpServerTool(Name = "ontology_get_rules", Title = "List business rules", ReadOnly = true)]
    [Description("Get business rules, optionally filtered by associated entity type")]
    public async Task<string> GetRulesAsync(
        [Description("Filter by entity type name")] string? entity = null)
    {
        var rules = await _rules.GetAllAsync(entity);
        var arr = new JsonArray();
        foreach (var r in rules)
        {
            arr.Add(new JsonObject
            {
                ["name"] = r.Name,
                ["condition"] = r.ConditionNl,
                ["action"] = r.ActionNl,
                ["priority"] = r.Priority,
                ["state"] = r.State
            });
        }
        return JsonSerializer.Serialize(arr);
    }

    [McpServerTool(Name = "ontology_get_instances", Title = "List instances", ReadOnly = true)]
    [Description("Get instances of a given entity type")]
    public async Task<string> GetInstancesAsync(
        [Description("Entity type name (required)")] string type)
    {
        var instances = await _instances.GetAllAsync(type);
        return JsonSerializer.Serialize(instances);
    }

    [McpServerTool(Name = "ontology_get_instance", Title = "Get a single instance", ReadOnly = true)]
    [Description("Get a single instance by type and ID")]
    public async Task<string> GetInstanceAsync(
        [Description("Entity type name (required)")] string type,
        [Description("Instance ID (required)")] string id)
    {
        var instance = await _instances.GetByIdAsync(type, id);
        if (instance == null)
            return JsonSerializer.Serialize(new McpError { Message = $"Instance '{type}/{id}' not found" }, AppJsonSerializerContext.Default.McpError);
        return JsonSerializer.Serialize(instance);
    }

    [McpServerTool(Name = "ontology_reason", Title = "Perform LLM reasoning")]
    [Description("Perform LLM-based reasoning with ontology context retrieval and confidence scoring")]
    public async Task<string> ReasonAsync(
        [Description("Business question (required)")] string question,
        [Description("Optional JSON array of entity IDs like [\"Order/100\"]")] string? entity_ids = null,
        [Description("Optional reasoning depth: 'fast', 'standard', or 'deep'")] string? depth = null,
        [Description("Optional JSON array of live query definitions like [{\"datasource_id\":\"...\",\"query_name\":\"...\"}]")] string? live_queries = null,
        [Description("Optional prompt template name")] string? template_name = null,
        [Description("Set to 'true' to bypass semantic cache")] string? cache_bypass = null)
    {
        var entityIds = !string.IsNullOrEmpty(entity_ids)
            ? JsonSerializer.Deserialize<List<string>>(entity_ids)
            : null;
        var liveQueryDefs = !string.IsNullOrEmpty(live_queries)
            ? JsonSerializer.Deserialize<List<LiveQueryDef>>(live_queries, AppJsonSerializerContext.Default.ListLiveQueryDef)
            : null;
        var bypass = string.Equals(cache_bypass, "true", StringComparison.OrdinalIgnoreCase);
        var result = await _reasoning.ReasonAsync(question, entityIds, depth, liveQueryDefs, template_name, bypass);
        var actionsArr = new JsonArray();
        foreach (var a in result.Actions)
        {
            actionsArr.Add(new JsonObject
            {
                ["action"] = a.Action,
                ["target_entity"] = a.TargetEntity,
                ["params"] = a.Params?.DeepClone()
            });
        }
        return JsonSerializer.Serialize(new JsonObject
        {
            ["conclusion"] = result.Conclusion,
            ["confidence"] = result.Confidence,
            ["confidence_level"] = result.ConfidenceLevel,
            ["reasoning_chain"] = JsonSerializer.SerializeToNode(result.ReasoningChain),
            ["actions"] = actionsArr
        });
    }

    [McpServerTool(Name = "ontology_validate", Title = "Validate a proposed decision")]
    [Description("Check a proposed decision against defined business rules")]
    public async Task<string> ValidateAsync(
        [Description("Action to validate (required)")] string action,
        [Description("Target entity identifier")] string? target_entity = null)
    {
        var rules = await _rules.GetAllAsync();
        var relevantRules = rules.Where(r => r.State == "active").ToList();
        var violations = new List<string>();
        foreach (var rule in relevantRules)
        {
            if (!string.IsNullOrEmpty(target_entity) &&
                rule.AppliesToEntityTypes.Contains(target_entity))
            {
                violations.Add($"Rule '{rule.Name}' applies ({rule.ConditionNl} \u2192 {rule.ActionNl})");
            }
        }
        return JsonSerializer.Serialize(new JsonObject
        {
            ["is_valid"] = violations.Count == 0,
            ["applicable_rules"] = JsonSerializer.SerializeToNode(violations),
            ["explanation"] = violations.Count > 0
                ? "Rules exist that apply to this entity and action combination"
                : "No rule violations detected"
        });
    }

    [McpServerTool(Name = "ontology_explain", Title = "Explain a previous decision", ReadOnly = true)]
    [Description("Retrieve the full audit trail for a previous decision")]
    public async Task<string> ExplainAsync(
        [Description("Decision/execution ID (required)")] string execution_id)
    {
        var record = await _audit.GetByDecisionIdAsync(execution_id);
        if (record == null)
            return JsonSerializer.Serialize(new McpError { Message = $"No audit record found for execution_id '{execution_id}'" }, AppJsonSerializerContext.Default.McpError);
        return JsonSerializer.Serialize(new JsonObject
        {
            ["decision_id"] = record.DecisionId,
            ["timestamp"] = record.Timestamp,
            ["agent_id"] = record.AgentId,
            ["question"] = record.Question,
            ["conclusion"] = record.FinalConclusion,
            ["confidence"] = record.Confidence,
            ["reasoning_chain"] = JsonSerializer.SerializeToNode(record.ReasoningChain),
            ["actions"] = record.Actions != null ? JsonSerializer.SerializeToNode(record.Actions, AppJsonSerializerContext.Default.ListDecisionAction) : null
        });
    }

    // --- New tools added by extend-mcp-tools change ---

    [McpServerTool(Name = "ontology_search", Title = "Semantic search", ReadOnly = true)]
    [Description("Perform natural-language semantic search over entity types and relationships")]
    public async Task<string> SearchAsync(
        [Description("Natural language query (required)")] string query,
        [Description("Maximum results (default 10, max 50)")] int? limit = 10)
    {
        if (string.IsNullOrWhiteSpace(query))
            return JsonSerializer.Serialize(new McpError { Code = "INVALID_ARGUMENT", Message = "Query must not be empty" }, AppJsonSerializerContext.Default.McpError);

        var maxResults = Math.Min(Math.Max(1, limit ?? 10), 50);

        try
        {
            var context = await _contextRetrieval.RetrieveContextAsync(query);
            var results = new List<ToolSearchResult>();

            foreach (var entity in context.Entities.Take(maxResults))
            {
                results.Add(new ToolSearchResult
                {
                    Kind = "entity",
                    Name = entity.Name,
                    Description = entity.Description,
                    Score = 0.9,
                    MatchedTerms = [query]
                });
            }

            foreach (var rel in context.Relationships.Take(maxResults - results.Count))
            {
                results.Add(new ToolSearchResult
                {
                    Kind = "relationship",
                    Name = rel.Name,
                    Description = rel.Description ?? $"{rel.SourceEntityType} -> {rel.TargetEntityType}",
                    Score = 0.7,
                    MatchedTerms = [query]
                });
            }

            return JsonSerializer.Serialize(results.OrderByDescending(r => r.Score).Take(maxResults), AppJsonSerializerContext.Default.ListToolSearchResult);
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new McpError { Code = "INTERNAL", Message = $"ContextRetrievalService error: {ex.Message}" }, AppJsonSerializerContext.Default.McpError);
        }
    }

    [McpServerTool(Name = "ontology_inspect_drift", Title = "Inspect drift", ReadOnly = true)]
    [Description("Return current concept-drift status for each registered datasource")]
    public async Task<string> InspectDriftAsync()
    {
        var report = await _notifications.GetLatestDriftSnapshotAsync();
        return JsonSerializer.Serialize(report, AppJsonSerializerContext.Default.ToolDriftReport);
    }

    [McpServerTool(Name = "ontology_version_diff", Title = "Version diff", ReadOnly = true)]
    [Description("Compute delta between two version snapshots")]
    public async Task<string> VersionDiffAsync(
        [Description("From version tag (required)")] string from,
        [Description("To version tag (required)")] string to)
    {
        try
        {
            var diff = await _versionDiff.ComputeDiffAsync(from, to);
            return JsonSerializer.Serialize(diff, AppJsonSerializerContext.Default.ToolVersionDiff);
        }
        catch (KeyNotFoundException ex)
        {
            return JsonSerializer.Serialize(new McpError { Code = "NOT_FOUND", Message = ex.Message }, AppJsonSerializerContext.Default.McpError);
        }
    }

    [McpServerTool(Name = "ontology_batch_reason", Title = "Batch reasoning")]
    [Description("Run multiple reasoning requests with bounded parallelism and unified confidence rollup")]
    public async Task<string> BatchReasonAsync(
        [Description("JSON array of { question, entity_ids? } objects (required, min 1)")] string questions)
    {
        var items = JsonSerializer.Deserialize<List<BatchReasonItem>>(questions, AppJsonSerializerContext.Default.ListBatchReasonItem);
        if (items == null || items.Count == 0)
            return JsonSerializer.Serialize(new McpError { Code = "INVALID_ARGUMENT", Message = "Questions array must not be empty" }, AppJsonSerializerContext.Default.McpError);

        try
        {
            var result = await _batchReasoning.RunBatchAsync(items);
            return JsonSerializer.Serialize(result, AppJsonSerializerContext.Default.ToolBatchReasonResult);
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new McpError { Code = "INTERNAL", Message = ex.Message }, AppJsonSerializerContext.Default.McpError);
        }
    }

    [McpServerTool(Name = "ontology_subscribe", Title = "Subscribe to events")]
    [Description("Register a subscription to platform domain events")]
    public async Task<string> SubscribeAsync(
        [Description("JSON array of event types, or [\"*\"] for all (required)")] string event_types)
    {
        var types = JsonSerializer.Deserialize<List<string>>(event_types);
        if (types == null || types.Count == 0)
            return JsonSerializer.Serialize(new McpError { Code = "INVALID_ARGUMENT", Message = "event_types must be a non-empty array" }, AppJsonSerializerContext.Default.McpError);

        var unknown = types.Where(t => t != "*" && !EventTypes.All.Contains(t)).ToList();
        if (unknown.Count > 0)
            return JsonSerializer.Serialize(new McpError { Code = "INVALID_ARGUMENT", Message = $"Unknown event type(s): {string.Join(", ", unknown)}. Valid types: {string.Join(", ", EventTypes.All)}" }, AppJsonSerializerContext.Default.McpError);

        var sub = _eventBus.RegisterSubscription(types);
        return JsonSerializer.Serialize(new ToolEventSubscription
        {
            SubscriptionId = sub.Id,
            EventTypes = sub.EventTypes,
            ExpiresAt = sub.ExpiresAt
        }, AppJsonSerializerContext.Default.ToolEventSubscription);
    }

    [McpServerTool(Name = "ontology_poll_events", Title = "Poll events", ReadOnly = true)]
    [Description("Retrieve pending events for a subscription (polling fallback when SDK does not support notifications)")]
    public async Task<string> PollEventsAsync(
        [Description("Subscription ID (required)")] string subscription_id,
        [Description("Last received event ID (optional)")] string? last_event_id = null)
    {
        var sub = _eventBus.GetSubscription(subscription_id);
        if (sub == null)
            return JsonSerializer.Serialize(new McpError { Code = "NOT_FOUND", Message = $"Subscription '{subscription_id}' not found" }, AppJsonSerializerContext.Default.McpError);

        var events = _eventBus.PollEvents(subscription_id, last_event_id);
        return JsonSerializer.Serialize(events, AppJsonSerializerContext.Default.ListDomainEvent);
    }

    [McpServerTool(Name = "ontology_trace", Title = "Causal trace", ReadOnly = true)]
    [Description("Reconstruct the causal chain for a previous decision from audit records")]
    public async Task<string> TraceAsync(
        [Description("Execution/decision ID (required)")] string execution_id)
    {
        try
        {
            var result = await _trace.BuildTraceAsync(execution_id);
            return JsonSerializer.Serialize(result, AppJsonSerializerContext.Default.ListToolTraceStep);
        }
        catch (KeyNotFoundException ex)
        {
            return JsonSerializer.Serialize(new McpError { Code = "NOT_FOUND", Message = ex.Message }, AppJsonSerializerContext.Default.McpError);
        }
    }
}
