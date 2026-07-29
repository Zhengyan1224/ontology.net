namespace OntologyPlatform.Models.McpTools;

public class ToolSearchResult
{
    public string Kind { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Score { get; set; }
    public List<string>? MatchedTerms { get; set; }
}

public class ToolDriftReport
{
    public List<ToolDriftDataSource> Datasources { get; set; } = [];
    public ToolDriftSummary Summary { get; set; } = new();
    public string? Note { get; set; }
}

public class ToolDriftDataSource
{
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? LastCheckAt { get; set; }
    public List<ToolDriftItem> DriftItems { get; set; } = [];
}

public class ToolDriftItem
{
    public string Kind { get; set; } = string.Empty;
    public string Object { get; set; } = string.Empty;
    public string Change { get; set; } = string.Empty;
}

public class ToolDriftSummary
{
    public int Total { get; set; }
    public int Drifted { get; set; }
}

public class ToolVersionDiff
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public ToolVersionDiffSummary Summary { get; set; } = new();
    public List<ToolChangeRecord> Changes { get; set; } = [];
}

public class ToolVersionDiffSummary
{
    public int Added { get; set; }
    public int Modified { get; set; }
    public int Deprecated { get; set; }
}

public class ToolChangeRecord
{
    public string Kind { get; set; } = string.Empty;
    public string ObjectType { get; set; } = string.Empty;
    public string ObjectName { get; set; } = string.Empty;
    public string? FromState { get; set; }
    public string? ToState { get; set; }
}

public class ToolBatchReasonResult
{
    public List<ToolBatchItem> Results { get; set; } = [];
    public ToolBatchRollup Rollup { get; set; } = new();
}

public class ToolBatchItem
{
    public string? Conclusion { get; set; }
    public double? Confidence { get; set; }
    public string? ConfidenceLevel { get; set; }
    public List<string>? ReasoningChain { get; set; }
    public List<object>? Actions { get; set; }
    public ToolBatchError? Error { get; set; }
}

public class ToolBatchError
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class ToolBatchRollup
{
    public double WorstConfidence { get; set; }
    public double AverageConfidence { get; set; }
    public string WorstDimension { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class ToolEventSubscription
{
    public string SubscriptionId { get; set; } = string.Empty;
    public List<string> EventTypes { get; set; } = [];
    public DateTime ExpiresAt { get; set; }
}

public class ToolTraceStep
{
    public int StepIndex { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<ToolEvidenceRef> EvidenceRefs { get; set; } = [];
}

public class ToolEvidenceRef
{
    public string Kind { get; set; } = string.Empty;
    public string Id { get; set; } = string.Empty;
}
