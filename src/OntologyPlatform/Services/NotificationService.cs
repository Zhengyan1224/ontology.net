using System.Collections.Concurrent;
using OntologyPlatform.Models;
using OntologyPlatform.Models.McpTools;

namespace OntologyPlatform.Services;

public class NotificationService
{
    private readonly ConcurrentBag<Notification> _notifications = [];

    public Task AddAsync(Notification notification)
    {
        _notifications.Add(notification);
        return Task.CompletedTask;
    }

    public Task<List<Notification>> GetAllAsync()
    {
        var list = _notifications.OrderByDescending(n => n.CreatedAt).ToList();
        return Task.FromResult(list);
    }

    public Task<List<Notification>> GetUnreadAsync()
    {
        var list = _notifications.Where(n => !n.Read)
            .OrderByDescending(n => n.CreatedAt).ToList();
        return Task.FromResult(list);
    }

    public Task MarkAsReadAsync(string id)
    {
        foreach (var n in _notifications)
        {
            if (n.Id == id) n.Read = true;
        }
        return Task.CompletedTask;
    }

    public Task ClearAsync()
    {
        _notifications.Clear();
        return Task.CompletedTask;
    }

    public Task<ToolDriftReport> GetLatestDriftSnapshotAsync()
    {
        var driftNotifications = _notifications
            .Where(n => n.Category == "drift")
            .GroupBy(n => n.Message.Split('\'')[1])
            .ToList();

        if (driftNotifications.Count == 0)
        {
            return Task.FromResult(new ToolDriftReport
            {
                Datasources = [],
                Summary = new ToolDriftSummary { Total = 0, Drifted = 0 },
                Note = "no_scan_yet"
            });
        }

        var datasources = driftNotifications.Select(g =>
        {
            var latest = g.OrderByDescending(n => n.CreatedAt).First();
            var isDrifted = latest.Severity == "warning";
            return new ToolDriftDataSource
            {
                Name = g.Key,
                Status = isDrifted ? "drifted" : "healthy",
                LastCheckAt = latest.CreatedAt,
                DriftItems = isDrifted
                    ? [new ToolDriftItem { Kind = "schema", Object = g.Key, Change = latest.Detail ?? "unknown" }]
                    : []
            };
        }).ToList();

        return Task.FromResult(new ToolDriftReport
        {
            Datasources = datasources,
            Summary = new ToolDriftSummary
            {
                Total = datasources.Count,
                Drifted = datasources.Count(d => d.Status == "drifted")
            }
        });
    }
}
