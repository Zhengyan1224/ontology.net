using System.Text.Json;
using System.Text.Json.Nodes;
using OntologyPlatform.Models;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services.Caching;
using OntologyPlatform.Services.ContextRetrieval;
using OntologyPlatform.Services.Events;
using OntologyPlatform.Services.LLM;
using OntologyPlatform.Services.Prompts;
using Serilog;

namespace OntologyPlatform.Services.Reasoning;

public class ReasoningService
{
    private readonly ILlmService _llm;
    private readonly ContextRetrievalService _contextRetrieval;
    private readonly InstanceRepository _instances;
    private readonly OntologySettings _settings;
    private readonly DomainEventBus? _eventBus;
    private readonly PromptTemplateService? _promptTemplates;
    private readonly ModelRouter? _modelRouter;
    private readonly SemanticCacheService? _semanticCache;
    private readonly LiveQueryExecutor? _liveQueryExecutor;
    private readonly DepthProfileResolver? _depthProfile;
    private readonly LlmConfig _llmConfig;
    private readonly IDiagnosticContext _diagnosticContext;

    public ReasoningService(
        ILlmService llm,
        ContextRetrievalService contextRetrieval,
        InstanceRepository instances,
        OntologySettings settings,
        LlmConfig llmConfig,
        IDiagnosticContext diagnosticContext,
        DomainEventBus? eventBus = null,
        PromptTemplateService? promptTemplates = null,
        ModelRouter? modelRouter = null,
        SemanticCacheService? semanticCache = null,
        LiveQueryExecutor? liveQueryExecutor = null,
        DepthProfileResolver? depthProfile = null)
    {
        _llm = llm;
        _contextRetrieval = contextRetrieval;
        _instances = instances;
        _settings = settings;
        _llmConfig = llmConfig;
        _diagnosticContext = diagnosticContext;
        _eventBus = eventBus;
        _promptTemplates = promptTemplates;
        _modelRouter = modelRouter;
        _semanticCache = semanticCache;
        _liveQueryExecutor = liveQueryExecutor;
        _depthProfile = depthProfile;
    }

    public async Task<DecisionResult> ReasonAsync(
        string question,
        List<string>? entityIds = null,
        string? depth = null,
        List<LiveQueryDef>? liveQueries = null,
        string? templateName = null,
        bool cacheBypass = false)
    {
        var profile = _depthProfile?.Resolve(depth) ?? new DepthProfile { Name = "standard", MaxEntities = 20, DataFreshnessCap = 1.0, ModelTaskType = "reasoning" };

        if (!cacheBypass && _semanticCache != null)
        {
            var cached = await _semanticCache.TryGetAsync(question);
            if (cached != null)
            {
                MetricsRegistry.CacheHitsTotal.Inc();
                var cachedDecision = JsonSerializer.Deserialize<DecisionResult>(cached.ResponseJson);
                if (cachedDecision != null)
                {
                    cachedDecision.ConfidenceDetail = new ConfidenceDetail
                    {
                        ReasoningConfidence = cachedDecision.ConfidenceDetail?.ReasoningConfidence ?? cachedDecision.Confidence,
                        RuleSupport = cachedDecision.ConfidenceDetail?.RuleSupport ?? 0.5,
                        DataFreshness = 1.0
                    };
                    return cachedDecision;
                }
            }
            MetricsRegistry.CacheMissesTotal.Inc();
        }

        var context = await _contextRetrieval.RetrieveContextAsync(question, profile.MaxEntities);

        var contextText = BuildContextText(context);
        string? instanceData = entityIds != null ? await LoadInstanceDataAsync(entityIds) : null;

        var liveQueryResults = _liveQueryExecutor != null && liveQueries != null && liveQueries.Count > 0
            ? await _liveQueryExecutor.ExecuteAsync(liveQueries)
            : "";

        string systemPrompt;
        string userPrompt;

        if (_promptTemplates != null)
        {
            var template = _promptTemplates.GetTemplate(templateName ?? "reasoning");
            if (template != null)
            {
                systemPrompt = template.System;
                userPrompt = _promptTemplates.Render(template, question, contextText,
                    instanceData != null ? JsonSerializer.Serialize(instanceData) : null,
                    !string.IsNullOrEmpty(liveQueryResults) ? liveQueryResults : null);
            }
            else
            {
                (systemPrompt, userPrompt) = BuildDefaultPrompts(question, contextText, instanceData, liveQueryResults);
            }
        }
        else
        {
            (systemPrompt, userPrompt) = BuildDefaultPrompts(question, contextText, instanceData, liveQueryResults);
        }

        var model = _modelRouter?.Resolve(profile.ModelTaskType, profile.Name) ?? _llmConfig.Model;

        var sw = System.Diagnostics.Stopwatch.StartNew();
        MetricsRegistry.ReasoningCallsTotal.Inc();

        var rawLlmOutput = await _llm.ChatAsync(systemPrompt, userPrompt, model);
        sw.Stop();
        MetricsRegistry.ReasoningDuration.Observe(sw.Elapsed.TotalSeconds);

        ReasoningResult? result;
        try
        {
            result = JsonSerializer.Deserialize<ReasoningResult>(rawLlmOutput);
        }
        catch (JsonException)
        {
            result = null;
        }

        var decision = new DecisionResult
        {
            DecisionId = Guid.NewGuid().ToString(),
            Question = question,
            Conclusion = result?.Conclusion ?? rawLlmOutput,
            ReasoningChain = result?.ReasoningChain ?? [],
            Actions = result?.Actions?.Select(a => new DecisionAction
            {
                Action = a.Action ?? "",
                Params = a.Params ?? [],
                TargetEntity = a.TargetEntity ?? ""
            }).ToList() ?? [],
            Timestamp = DateTime.UtcNow,
            RawLlmOutput = rawLlmOutput,
            InputData = instanceData
        };

        decision.ConfidenceDetail = new ConfidenceDetail
        {
            ReasoningConfidence = result?.Confidence ?? 0.5,
            RuleSupport = CalculateRuleSupport(context, question),
            DataFreshness = profile.DataFreshnessCap
        };

        decision.Confidence = decision.ConfidenceDetail.ReasoningConfidence
                              * decision.ConfidenceDetail.RuleSupport
                              * decision.ConfidenceDetail.DataFreshness;

        decision.ConfidenceLevel = decision.Confidence >= 0.9 ? "high"
            : decision.Confidence >= _settings.ConfidenceThreshold ? "medium"
            : "low";

        _eventBus?.Publish(new DomainEvent
        {
            EventType = EventTypes.DecisionCompleted,
            Payload = JsonSerializer.Serialize(new { decision.DecisionId, decision.Question, decision.Confidence, decision.ConfidenceLevel }),
            PublishedAt = DateTime.UtcNow
        });

        _diagnosticContext.Set("DecisionId", decision.DecisionId);
        _diagnosticContext.Set("Confidence", decision.Confidence);
        _diagnosticContext.Set("ConfidenceLevel", decision.ConfidenceLevel);
        _diagnosticContext.Set("ModelUsed", model);
        _diagnosticContext.Set("Depth", profile.Name);

        if (!cacheBypass && _semanticCache != null)
        {
            var responseJson = JsonSerializer.Serialize(decision);
            await _semanticCache.SetAsync(question, responseJson);
        }

        return decision;
    }

    private static (string system, string user) BuildDefaultPrompts(string question, string contextText, object? instanceData, string liveQueryResults)
    {
        var system = """
            You are an ontology reasoning engine. Use the provided ontology context to answer business questions.
            You must:
            1. Analyze the question using the ontology context (entity types, relationships, and rules)
            2. Provide a clear conclusion
            3. Show your reasoning chain step by step
            4. Cite specific rules when applicable
            5. Rate your confidence (0.0 to 1.0)

            Return your response in JSON format:
            {
                "conclusion": "your conclusion here",
                "reasoningChain": ["step 1", "step 2", ...],
                "confidence": 0.0-1.0,
                "actions": [
                    {
                        "action": "action_name",
                        "params": {},
                        "targetEntity": "entity_id"
                    }
                ]
            }
            """;

        var user = $"Question: {question}\n\nOntology Context:\n{contextText}";
        if (instanceData != null)
        {
            user += $"\n\nInstance Data:\n{JsonSerializer.Serialize(instanceData)}";
        }
        if (!string.IsNullOrEmpty(liveQueryResults))
        {
            user += $"\n\n{liveQueryResults}";
        }

        return (system, user);
    }

    private static string BuildContextText(OntologyContext context)
    {
        var parts = new List<string>();

        if (context.Entities.Count > 0)
        {
            parts.Add("=== Entity Types ===");
            foreach (var entity in context.Entities)
            {
                parts.Add($"- {entity.Name}: {entity.Description}");
                if (entity.Attributes.Count > 0)
                {
                    var attrs = string.Join(", ", entity.Attributes.Select(a => $"{a.Name} ({a.DataType})"));
                    parts.Add($"  Attributes: {attrs}");
                }
            }
        }

        if (context.Relationships.Count > 0)
        {
            parts.Add("=== Relationships ===");
            foreach (var rel in context.Relationships)
            {
                parts.Add($"- ({rel.SourceEntityType}) -[{rel.Name}]-> ({rel.TargetEntityType})");
            }
        }

        if (context.Rules.Count > 0)
        {
            parts.Add("=== Business Rules ===");
            foreach (var rule in context.Rules.Where(r => r.State == "active"))
            {
                parts.Add($"- {rule.Name}: {rule.ConditionNl} → {rule.ActionNl} (priority: {rule.Priority})");
            }
        }

        return string.Join("\n", parts);
    }

    private double CalculateRuleSupport(OntologyContext context, string question)
    {
        var activeRules = context.Rules.Where(r => r.State == "active").ToList();
        if (activeRules.Count == 0) return 0.5;

        var relevantRules = activeRules
            .Where(r => question.Contains(r.ConditionNl.Substring(0, Math.Min(10, r.ConditionNl.Length)),
                         StringComparison.OrdinalIgnoreCase))
            .ToList();

        return relevantRules.Count > 0
            ? Math.Min(1.0, (double)relevantRules.Count / activeRules.Count * 2)
            : 0.5;
    }

    private async Task<string?> LoadInstanceDataAsync(List<string> entityIds)
    {
        var data = new Dictionary<string, object?>();
        foreach (var entityId in entityIds)
        {
            var parts = entityId.Split('/');
            if (parts.Length == 2)
            {
                var type = parts[0];
                var id = parts[1];
                var instance = await _instances.GetByIdAsync(type, id);
                if (instance != null)
                    data[entityId] = instance;
            }
        }
        return data.Count > 0 ? JsonSerializer.Serialize(data) : null;
    }


}
