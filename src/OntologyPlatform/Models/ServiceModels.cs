using System.Text.Json.Serialization;
using OntologyPlatform.Services.SemiAutoBuilder;

namespace OntologyPlatform.Models;

public class ReasoningResult
{
    public string? Conclusion { get; set; }
    public List<string>? ReasoningChain { get; set; }
    public double Confidence { get; set; }
    public List<ActionResult>? Actions { get; set; }
}

public class ActionResult
{
    public string? Action { get; set; }
    public System.Text.Json.Nodes.JsonObject? Params { get; set; }
    public string? TargetEntity { get; set; }
}

public class SemanticCheckResult
{
    public List<SemanticContradiction> Contradictions { get; set; } = [];
    public bool Ok { get; set; }
}

public class SemanticContradiction
{
    public string Severity { get; set; } = "warning";
    public string Message { get; set; } = string.Empty;
    public string? Entity { get; set; }
}

public class HealthCheckResponse
{
    public string Status { get; set; } = string.Empty;
    public Dictionary<string, HealthComponent> Components { get; set; } = [];
    public DateTime Timestamp { get; set; }
}

public class HealthComponent
{
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class SseTokenEvent
{
    public string Type { get; set; } = "token";
    public string Content { get; set; } = string.Empty;
}

public class SseMetaEvent
{
    public string Type { get; set; } = "meta";
    public double Confidence { get; set; }
    public string ConfidenceLevel { get; set; } = string.Empty;
}

public class SseDoneEvent
{
    public string Type { get; set; } = "done";
}

public class SseErrorEvent
{
    public string Type { get; set; } = "error";
    public string Message { get; set; } = string.Empty;
}

public class ProblemDetails
{
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Status { get; set; }
    public string Detail { get; set; } = string.Empty;
    public string Instance { get; set; } = string.Empty;
}

public class McpError
{
    public string? Code { get; set; }
    public string? Message { get; set; }
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
}

public class FeedbackResponse
{
    public string Status { get; set; } = "received";
    public string ExecutionId { get; set; } = string.Empty;
    public bool ExecutionsRecorded { get; set; } = true;
    public List<string> InstancesUpdated { get; set; } = [];
}

public class DatasourceTestResponse
{
    public bool Connected { get; set; }
}

public class ScanResponse
{
    public string DataSource { get; set; } = string.Empty;
    public int ScannedTables { get; set; }
    public int ScannedViews { get; set; }
    public int ScannedProcedures { get; set; }
    public List<EntitySuggestion> Entities { get; set; } = [];
    public List<RelationshipSuggestion> Relationships { get; set; } = [];
}

public class SuggestResponse
{
    public string DataSource { get; set; } = string.Empty;
    public List<EntitySuggestion> Entities { get; set; } = [];
    public List<RelationshipSuggestion> Relationships { get; set; } = [];
}

public class ApplySuggestResponse
{
    public List<string> Applied { get; set; } = [];
}

public class ScanAndSuggestResponse
{
    public List<TableSchema> Tables { get; set; } = [];
    public List<EntitySuggestion> Entities { get; set; } = [];
    public List<RelationshipSuggestion> Relationships { get; set; } = [];
}

public class PluginReloadResponse
{
    public string Status { get; set; } = string.Empty;
}

public class ImportSummaryResponse
{
    public int Created { get; set; }
    public int Skipped { get; set; }
}

public class RollbackResponse
{
    public string Status { get; set; } = "rolled_back";
    public string Version { get; set; } = string.Empty;
}

public class CallbackPayload
{
    public string DecisionId { get; set; } = string.Empty;
    public string? Conclusion { get; set; }
    public double Confidence { get; set; }
    public string? ConfidenceLevel { get; set; }
    public List<string>? ReasoningChain { get; set; }
    public List<DecisionAction>? Actions { get; set; }
    public DateTime Timestamp { get; set; }
}

public class CallbackResult
{
    public bool Success { get; set; }
    public string DecisionId { get; set; } = string.Empty;
    public string? CallbackUrl { get; set; }
    public string? Error { get; set; }
    public int Attempts { get; set; }
}

public class ReasoningResponse
{
    public string DecisionId { get; set; } = string.Empty;
    public string? Conclusion { get; set; }
    public List<string>? ReasoningChain { get; set; }
    public double Confidence { get; set; }
    public string? ConfidenceLevel { get; set; }
    public ConfidenceDetail? ConfidenceDetail { get; set; }
    public List<DecisionAction>? Actions { get; set; }
    public string? AgentId { get; set; }
    public DateTime Timestamp { get; set; }
    public string? Question { get; set; }
    public string? CallbackStatus { get; set; }
    public List<CallbackResult>? CallbackTargets { get; set; }
} 
