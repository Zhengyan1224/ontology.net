using System.Text.Json;
using Microsoft.Extensions.Options;
using OntologyPlatform.Models;
using OntologyPlatform.Models.McpTools;
using OntologyPlatform.Services.Reasoning;

namespace OntologyPlatform.Services.Reasoning;

public class BatchReasoningService
{
    private readonly ReasoningService _reasoningService;
    private readonly McpEventsConfig _config;
    private readonly SemaphoreSlim _throttle;

    public BatchReasoningService(ReasoningService reasoningService, IOptions<McpEventsConfig> config)
    {
        _reasoningService = reasoningService;
        _config = config.Value;
        _throttle = new SemaphoreSlim(_config.MaxBatchConcurrency, _config.MaxBatchConcurrency);
    }

    public async Task<ToolBatchReasonResult> RunBatchAsync(List<BatchReasonItem> questions)
    {
        if (questions.Count == 0)
            throw new ArgumentException("Questions list must not be empty");

        var results = new List<ToolBatchItem>(questions.Count);
        var confidences = new List<double>();

        var tasks = questions.Select(async item =>
        {
            await _throttle.WaitAsync();
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_config.BatchTimeoutSeconds));
                var decision = await _reasoningService.ReasonAsync(item.Question, item.EntityIds);
                lock (confidences)
                {
                    confidences.Add(decision.Confidence);
                }
                return new ToolBatchItem
                {
                    Conclusion = decision.Conclusion,
                    Confidence = decision.Confidence,
                    ConfidenceLevel = decision.ConfidenceLevel,
                    ReasoningChain = decision.ReasoningChain,
                    Actions = decision.Actions.Select(a => new
                    {
                        action = a.Action,
                        target_entity = a.TargetEntity,
                        @params = a.Params
                    }).Cast<object>().ToList()
                };
            }
            catch (Exception ex)
            {
                return new ToolBatchItem
                {
                    Error = new ToolBatchError
                    {
                        Code = ex is TaskCanceledException or OperationCanceledException ? "TIMEOUT" : "INTERNAL",
                        Message = ex.Message
                    }
                };
            }
            finally
            {
                _throttle.Release();
            }
        });

        results = (await Task.WhenAll(tasks)).ToList();

        var successful = results.Where(r => r.Error == null).ToList();

        return new ToolBatchReasonResult
        {
            Results = results,
            Rollup = new ToolBatchRollup
            {
                Count = successful.Count,
                WorstConfidence = successful.Count > 0 ? successful.Min(r => r.Confidence ?? 0) : 0,
                AverageConfidence = successful.Count > 0 ? successful.Average(r => r.Confidence ?? 0) : 0,
                WorstDimension = successful.Count > 0
                    ? (successful.Min(r => r.Confidence ?? 0) < 0.5 ? "reasoning" : "overall")
                    : "none"
            }
        };
    }
}

public class BatchReasonItem
{
    public string Question { get; set; } = string.Empty;
    public List<string>? EntityIds { get; set; }
}
