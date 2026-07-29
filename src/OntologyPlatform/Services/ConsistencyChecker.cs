using System.Text.Json;
using Neo4j.Driver;
using OntologyPlatform.Models;
using OntologyPlatform.Services.Events;
using OntologyPlatform.Services.LLM;

namespace OntologyPlatform.Services;

public class ConsistencyChecker
{
    private readonly Neo4jService _neo4j;
    private readonly NotificationService _notifications;
    private readonly ILlmService _llm;
    private readonly ILogger<ConsistencyChecker> _logger;
    private readonly DomainEventBus? _eventBus;

    public ConsistencyChecker(Neo4jService neo4j, NotificationService notifications, ILlmService llm, ILogger<ConsistencyChecker> logger, DomainEventBus? eventBus = null)
    {
        _neo4j = neo4j;
        _notifications = notifications;
        _llm = llm;
        _logger = logger;
        _eventBus = eventBus;
    }

    public async Task<List<ConsistencyViolation>> CheckAllAsync()
    {
        var violations = new List<ConsistencyViolation>();
        violations.AddRange(await CheckCyclesAsync());
        violations.AddRange(await CheckDanglingReferencesAsync());
        violations.AddRange(await CheckDuplicateNamesAsync());
        violations.AddRange(await CheckOrphanedNodesAsync());
        return violations;
    }

    public async Task<List<ConsistencyViolation>> CheckCyclesAsync()
    {
        var violations = new List<ConsistencyViolation>();
        var cypher = """
            MATCH path = (a:EntityType)-[:SUB_TYPE_OF*]->(a)
            RETURN a.name AS name, length(path) AS cycleLength
            """;
        var records = await _neo4j.ReadAsync(cypher);
        foreach (var record in records)
        {
            violations.Add(new ConsistencyViolation
            {
                Type = "cycle",
                Severity = "error",
                Message = $"检测到循环继承: {record["name"].As<string>()}",
                EntityName = record["name"].As<string>()
            });
        }
        return violations;
    }

    public async Task<List<ConsistencyViolation>> CheckDanglingReferencesAsync()
    {
        var violations = new List<ConsistencyViolation>();
        var cypher = """
            MATCH (r:BusinessRule)
            WHERE NOT EXISTS {
                MATCH (r)-[:APPLIES_TO]->(:EntityType)
            }
            RETURN r.name AS name
            """;
        var records = await _neo4j.ReadAsync(cypher);
        foreach (var record in records)
        {
            violations.Add(new ConsistencyViolation
            {
                Type = "dangling_reference",
                Severity = "error",
                Message = $"规则 '{record["name"].As<string>()}' 引用了不存在的实体类型",
                EntityName = record["name"].As<string>()
            });
        }

        var relationshipCypher = """
            MATCH (r:Relationship)
            WHERE NOT EXISTS {
                MATCH (:EntityType {name: r.sourceEntityType})
            } OR NOT EXISTS {
                MATCH (:EntityType {name: r.targetEntityType})
            }
            RETURN r.name AS name, r.sourceEntityType AS source, r.targetEntityType AS target
            """;
        var relRecords = await _neo4j.ReadAsync(relationshipCypher);
        foreach (var record in relRecords)
        {
            violations.Add(new ConsistencyViolation
            {
                Type = "dangling_reference",
                Severity = "error",
                Message = $"关系 '{record["name"].As<string>()}' 引用了不存在的实体类型",
                EntityName = record["name"].As<string>()
            });
        }
        return violations;
    }

    public async Task<List<ConsistencyViolation>> CheckDuplicateNamesAsync()
    {
        var violations = new List<ConsistencyViolation>();
        var cypher = """
            MATCH (e:EntityType)
            WITH e.name AS name, count(*) AS cnt
            WHERE cnt > 1
            RETURN name, cnt
            """;
        var records = await _neo4j.ReadAsync(cypher);
        foreach (var record in records)
        {
            violations.Add(new ConsistencyViolation
            {
                Type = "duplicate",
                Severity = "error",
                Message = $"实体类型 '{record["name"].As<string>()}' 存在 {record["cnt"].As<long>()} 个重复",
                EntityName = record["name"].As<string>()
            });
        }
        return violations;
    }

    public async Task<List<ConsistencyViolation>> CheckOrphanedNodesAsync()
    {
        var violations = new List<ConsistencyViolation>();
        var cypher = """
            MATCH (e:EntityType)
            WHERE NOT (e)--()
            RETURN e.name AS name
            """;
        var records = await _neo4j.ReadAsync(cypher);
        foreach (var record in records)
        {
            violations.Add(new ConsistencyViolation
            {
                Type = "orphan",
                Severity = "warning",
                Message = $"实体类型 '{record["name"].As<string>()}' 没有任何关联关系",
                EntityName = record["name"].As<string>()
            });
        }
        return violations;
    }

    public async Task AssertNoViolationsAsync()
    {
        var violations = await CheckAllAsync();
        var errors = violations.Where(v => v.Severity == "error").ToList();
        if (errors.Count > 0)
        {
            var messages = string.Join("; ", errors.Select(e => e.Message));
            throw new ConsistencyViolationException(messages);
        }
        foreach (var v in violations)
        {
            await _notifications.AddAsync(new Notification
            {
                Severity = v.Severity == "error" ? "error" : "warning",
                Category = "consistency",
                Message = v.Message,
                Detail = $"类型: {v.Type}"
            });
        }
    }

    public async Task CheckSemanticContradictionsAsync(string? changedEntity = null, string? changedRule = null)
    {
        try
        {
            var context = await BuildSemanticContextAsync(changedEntity, changedRule);
            if (string.IsNullOrEmpty(context))
                return;

            var systemPrompt = """
                你是本体一致性审计员。请检查以下本体定义是否存在语义矛盾，包括：
                1. 实体类型描述与属性/关系定义不一致
                2. 规则条件与规则动作逻辑矛盾
                3. 不同规则之间存在冲突（相同实体不同行为）
                4. 关系定义与实体类型语义不符

                请以 JSON 格式返回: {"contradictions": [{"severity":"error|warning","message":"...","entity":"..."}], "ok": true|false}
                如果没有矛盾，返回 {"contradictions": [], "ok": true}
                """;

            var response = await _llm.ChatAsync(systemPrompt, context);
            var result = System.Text.Json.JsonSerializer.Deserialize<SemanticCheckResult>(response,
                new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower });

            if (result?.Contradictions != null)
            {
                foreach (var c in result.Contradictions)
                {
                    await _notifications.AddAsync(new Notification
                    {
                        Severity = c.Severity == "error" ? "error" : "warning",
                        Category = "semantic",
                        Message = c.Message,
                        Detail = changedEntity != null ? $"实体: {changedEntity}" : $"规则: {changedRule}"
                    });
                }

                var hasError = result.Contradictions.Any(c => c.Severity == "error");
                _eventBus?.Publish(new DomainEvent
                {
                    EventType = hasError ? EventTypes.SemanticConflictDetected : EventTypes.RuleConflictDetected,
                    Payload = JsonSerializer.Serialize(new
                    {
                        count = result.Contradictions.Count,
                        entity = changedEntity,
                        rule = changedRule,
                        severity = hasError ? "error" : "warning"
                    }),
                    PublishedAt = DateTime.UtcNow
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "语义矛盾检查失败");
        }
    }

    private async Task<string> BuildSemanticContextAsync(string? changedEntity, string? changedRule)
    {
        var sb = new System.Text.StringBuilder();

        if (!string.IsNullOrEmpty(changedEntity))
        {
            var cypher = "MATCH (e:EntityType {name: $name}) RETURN e";
            var records = await _neo4j.ReadAsync(cypher, new { name = changedEntity });
            foreach (var r in records)
            {
                sb.AppendLine($"实体类型: {r["e"].As<INode>().Properties["name"].As<string>()}");
                sb.AppendLine($"  描述: {r["e"].As<INode>().Properties["description"].As<string>()}");
            }
        }

        if (!string.IsNullOrEmpty(changedRule))
        {
            var cypher = "MATCH (r:BusinessRule {name: $name}) RETURN r";
            var records = await _neo4j.ReadAsync(cypher, new { name = changedRule });
            foreach (var r in records)
            {
                var node = r["r"].As<INode>();
                sb.AppendLine($"业务规则: {node.Properties["name"].As<string>()}");
                sb.AppendLine($"  条件: {node.Properties["conditionNl"].As<string>()}");
                sb.AppendLine($"  动作: {node.Properties["actionNl"].As<string>()}");
            }
        }

        var relCypher = "MATCH (r:Relationship) RETURN r LIMIT 20";
        var relRecords = await _neo4j.ReadAsync(relCypher);
        foreach (var r in relRecords)
        {
            var node = r["r"].As<INode>();
            sb.AppendLine($"关系: {node.Properties["name"].As<string>()} ({node.Properties["sourceEntityType"]} -> {node.Properties["targetEntityType"]})");
        }

        return sb.ToString();
    }

    private class SemanticCheckResult
    {
        public List<SemanticContradiction> Contradictions { get; set; } = new();
        public bool Ok { get; set; }
    }

    private class SemanticContradiction
    {
        public string Severity { get; set; } = "warning";
        public string Message { get; set; } = string.Empty;
        public string? Entity { get; set; }
    }
}

public class ConsistencyViolation
{
    public string Type { get; set; } = string.Empty;
    public string Severity { get; set; } = "error";
    public string Message { get; set; } = string.Empty;
    public string? EntityName { get; set; }
}

public class ConsistencyViolationException : Exception
{
    public ConsistencyViolationException(string message) : base(message) { }
}
