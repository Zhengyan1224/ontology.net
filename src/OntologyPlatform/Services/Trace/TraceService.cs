using System.Text.Json;
using OntologyPlatform.Models;
using OntologyPlatform.Models.McpTools;

namespace OntologyPlatform.Services.Trace;

public class TraceService
{
    private readonly AuditService _audit;

    public TraceService(AuditService audit)
    {
        _audit = audit;
    }

    public async Task<ToolTraceResult> BuildTraceAsync(string executionId)
    {
        var record = await _audit.GetByDecisionIdAsync(executionId);
        if (record == null)
            throw new KeyNotFoundException($"No audit record found for execution_id '{executionId}'");

        var steps = new List<ToolTraceStep>();
        var stepIndex = 0;

        if (!string.IsNullOrEmpty(record.Question))
        {
            steps.Add(new ToolTraceStep
            {
                StepIndex = stepIndex++,
                Kind = "retrieval",
                Description = $"Question: {record.Question}",
                EvidenceRefs = []
            });
        }

        if (!string.IsNullOrEmpty(record.ReasoningChain))
        {
            var chainSteps = record.ReasoningChain.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (var chainStep in chainSteps)
            {
                steps.Add(new ToolTraceStep
                {
                    StepIndex = stepIndex++,
                    Kind = "inference",
                    Description = chainStep.Trim(),
                    EvidenceRefs = []
                });
            }
        }
        else
        {
            steps.Add(new ToolTraceStep
            {
                StepIndex = stepIndex++,
                Kind = "inference",
                Description = "Detailed reasoning chain unavailable for this record",
                EvidenceRefs = []
            });
        }

        if (record.ConfidenceDetail != null)
        {
            steps.Add(new ToolTraceStep
            {
                StepIndex = stepIndex++,
                Kind = "rule_application",
                Description = $"Confidence: reasoning={record.ConfidenceDetail.ReasoningConfidence:F2}, rule_support={record.ConfidenceDetail.RuleSupport:F2}, data_freshness={record.ConfidenceDetail.DataFreshness:F2}",
                EvidenceRefs = []
            });
        }

        if (record.CallbackStatus != null && record.CallbackStatus != "none")
        {
            steps.Add(new ToolTraceStep
            {
                StepIndex = stepIndex++,
                Kind = "callback",
                Description = $"Callback status: {record.CallbackStatus}",
                EvidenceRefs = []
            });
        }

        return new ToolTraceResult
        {
            ExecutionId = executionId,
            Steps = steps,
            Source = "audit+reasoning"
        };
    }
}

public class ToolTraceResult
{
    public string ExecutionId { get; set; } = string.Empty;
    public List<ToolTraceStep> Steps { get; set; } = [];
    public string Source { get; set; } = string.Empty;
}
