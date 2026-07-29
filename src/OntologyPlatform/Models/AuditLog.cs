namespace OntologyPlatform.Models;

public class AuditRecord
{
    public string DecisionId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? AgentId { get; set; }
    public string? Question { get; set; }
    public string? ContextUsed { get; set; }
    public string? InputData { get; set; }
    public string? ReasoningChain { get; set; }
    public string? RawLlmOutput { get; set; }
    public double Confidence { get; set; }
    public ConfidenceDetail? ConfidenceDetail { get; set; }
    public string? FinalConclusion { get; set; }
    public List<DecisionAction>? Actions { get; set; }
    public string? CallbackStatus { get; set; }
}

public class FeedbackRecord
{
    public string FeedbackId { get; set; } = Guid.NewGuid().ToString();
    public string ExecutionId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = string.Empty;
    public System.Text.Json.Nodes.JsonObject? Result { get; set; }
    public string? AgentId { get; set; }
}
