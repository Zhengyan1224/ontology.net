using System.Text.Json;
using OntologyPlatform.Models;
using OntologyPlatform;

namespace OntologyPlatform.Services;

public class AuditService
{
    private readonly string _storagePath;
    private readonly string _format;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public AuditService(AuditConfig config)
    {
        _storagePath = config.StoragePath;
        _format = config.Format;
        Directory.CreateDirectory(_storagePath);
    }

    public async Task RecordAsync(AuditRecord record)
    {
        await _lock.WaitAsync();
        try
        {
            var fileName = $"audit_{record.Timestamp:yyyyMMdd}.jsonl";
            var filePath = Path.Combine(_storagePath, fileName);
            var json = JsonSerializer.Serialize(record, AppJsonSerializerContext.Default.AuditRecord);
            await File.AppendAllTextAsync(filePath, json + Environment.NewLine);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<AuditRecord?> GetByDecisionIdAsync(string decisionId)
    {
        var files = Directory.GetFiles(_storagePath, "audit_*.jsonl");
        foreach (var file in files.OrderByDescending(f => f))
        {
            var lines = await File.ReadAllLinesAsync(file);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var auditRecord = JsonSerializer.Deserialize(line, AppJsonSerializerContext.Default.AuditRecord);
                if (auditRecord?.DecisionId == decisionId)
                    return auditRecord;
            }
        }
        return null;
    }

    public async Task<List<AuditRecord>> GetByTimeRangeAsync(DateTime from, DateTime to)
    {
        var results = new List<AuditRecord>();
        var files = Directory.GetFiles(_storagePath, "audit_*.jsonl");
        foreach (var file in files.OrderByDescending(f => f))
        {
            var lines = await File.ReadAllLinesAsync(file);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var record = JsonSerializer.Deserialize<AuditRecord>(line);
                if (record != null && record.Timestamp >= from && record.Timestamp <= to)
                    results.Add(record);
            }
        }
        return results.OrderByDescending(r => r.Timestamp).ToList();
    }

    public async Task RecordFeedbackAsync(FeedbackRecord feedback)
    {
        await _lock.WaitAsync();
        try
        {
            var fileName = $"feedback_{feedback.Timestamp:yyyyMMdd}.jsonl";
            var filePath = Path.Combine(_storagePath, fileName);
            var json = JsonSerializer.Serialize(feedback);
            await File.AppendAllTextAsync(filePath, json + Environment.NewLine);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<FeedbackRecord?> GetLatestFeedbackAsync(string executionId)
    {
        var files = Directory.GetFiles(_storagePath, "feedback_*.jsonl");
        foreach (var file in files.OrderByDescending(f => f))
        {
            var lines = await File.ReadAllLinesAsync(file);
            foreach (var line in lines.Reverse())
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var record = JsonSerializer.Deserialize<FeedbackRecord>(line);
                if (record?.ExecutionId == executionId)
                    return record;
            }
        }
        return null;
    }

    public async Task<List<FeedbackRecord>> GetFeedbackHistoryAsync(string executionId)
    {
        var results = new List<FeedbackRecord>();
        var files = Directory.GetFiles(_storagePath, "feedback_*.jsonl");
        foreach (var file in files.OrderByDescending(f => f))
        {
            var lines = await File.ReadAllLinesAsync(file);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var record = JsonSerializer.Deserialize<FeedbackRecord>(line);
                if (record?.ExecutionId == executionId)
                    results.Add(record);
            }
        }
        return results.OrderBy(r => r.Timestamp).ToList();
    }
}
