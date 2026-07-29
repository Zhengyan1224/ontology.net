using System.Text.Json.Nodes;

namespace OntologyPlatform.Models;

public class DecisionResult
{
    public string DecisionId { get; set; } = Guid.NewGuid().ToString();
    public string Conclusion { get; set; } = string.Empty;
    public List<string> ReasoningChain { get; set; } = [];
    public double Confidence { get; set; }
    public ConfidenceDetail ConfidenceDetail { get; set; } = new();
    public string ConfidenceLevel { get; set; } = "unknown";
    public List<DecisionAction> Actions { get; set; } = [];
    public string? Question { get; set; }
    public string? AgentId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public string? RawLlmOutput { get; set; }
    public string? InputData { get; set; }
    public string? CallbackStatus { get; set; }
}

public class ConfidenceDetail
{
    public double ReasoningConfidence { get; set; }
    public double RuleSupport { get; set; }
    public double DataFreshness { get; set; }
}

public class DecisionAction
{
    public string Action { get; set; } = string.Empty;
    public JsonObject? Params { get; set; }
    public string TargetEntity { get; set; } = string.Empty;
}

public class FeedbackRequest
{
    public string ExecutionId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public JsonObject? Result { get; set; }
}
