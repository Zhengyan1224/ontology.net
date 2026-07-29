using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.Options;
using OntologyPlatform.Models;

namespace OntologyPlatform.Services.Events;

public class DomainEventBus : IDisposable
{
    private readonly Channel<DomainEvent> _channel = Channel.CreateUnbounded<DomainEvent>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
    private readonly ConcurrentDictionary<string, Subscription> _subscriptions = new();
    private readonly McpEventsConfig _config;
    private readonly ILogger<DomainEventBus> _logger;
    private readonly CancellationTokenSource _cts = new();
    private Task? _dispatchTask;

    public DomainEventBus(IOptions<McpEventsConfig> config, ILogger<DomainEventBus> logger)
    {
        _config = config.Value;
        _logger = logger;
        _dispatchTask = Task.Run(() => DispatchLoopAsync(_cts.Token));
    }

    public Subscription RegisterSubscription(List<string> eventTypes)
    {
        var sub = new Subscription
        {
            Id = Guid.NewGuid().ToString(),
            EventTypes = eventTypes,
            ExpiresAt = DateTime.UtcNow.AddHours(_config.SubscriptionTtlHours),
            EventQueue = Channel.CreateBounded<DomainEvent>(
                new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest })
        };
        _subscriptions[sub.Id] = sub;
        _logger.LogInformation("Subscription {Id} registered for events: {Types}", sub.Id, string.Join(", ", eventTypes));
        return sub;
    }

    public void Unsubscribe(string subscriptionId)
    {
        if (_subscriptions.TryRemove(subscriptionId, out var sub))
        {
            sub.EventQueue.Writer.TryComplete();
        }
    }

    public void Publish(DomainEvent evt)
    {
        _channel.Writer.TryWrite(evt);
    }

    public Subscription? GetSubscription(string id)
    {
        return _subscriptions.TryGetValue(id, out var sub) ? sub : null;
    }

    public List<DomainEvent> PollEvents(string subscriptionId, string? lastEventId = null)
    {
        var sub = GetSubscription(subscriptionId);
        if (sub == null) return [];

        var events = new List<DomainEvent>();
        while (sub.EventQueue.Reader.TryRead(out var evt))
        {
            if (lastEventId == null || string.Compare(evt.EventId, lastEventId, StringComparison.Ordinal) > 0)
                events.Add(evt);
        }
        return events;
    }

    private async Task DispatchLoopAsync(CancellationToken ct)
    {
        await foreach (var evt in _channel.Reader.ReadAllAsync(ct))
        {
            foreach (var kvp in _subscriptions)
            {
                var sub = kvp.Value;
                if (sub.ExpiresAt < DateTime.UtcNow)
                {
                    Unsubscribe(sub.Id);
                    continue;
                }
                if (sub.EventTypes.Contains("*") || sub.EventTypes.Contains(evt.EventType))
                {
                    sub.EventQueue.Writer.TryWrite(evt);
                }
            }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        foreach (var kvp in _subscriptions)
        {
            kvp.Value.EventQueue.Writer.TryComplete();
        }
        _subscriptions.Clear();
    }
}

public class Subscription
{
    public string Id { get; set; } = string.Empty;
    public List<string> EventTypes { get; set; } = [];
    public DateTime ExpiresAt { get; set; }
    public Channel<DomainEvent> EventQueue { get; set; } = Channel.CreateBounded<DomainEvent>(
        new BoundedChannelOptions(100) { FullMode = BoundedChannelFullMode.DropOldest });
}
