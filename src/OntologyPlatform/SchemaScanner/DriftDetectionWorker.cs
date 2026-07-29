using System.Collections.Concurrent;
using System.Text.Json;
using OntologyPlatform.Models;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services;
using OntologyPlatform.Services.Events;
using OntologyPlatform.Services.SemiAutoBuilder;

namespace OntologyPlatform.SchemaScanner;

public class DriftDetectionWorker : BackgroundService
{
    private readonly SchemaScannerRegistry _registry;
    private readonly SemiAutoBuilderService _builder;
    private readonly EntityTypeRepository _entities;
    private readonly NotificationService _notifications;
    private readonly OntologySettings _settings;
    private readonly ILogger<DriftDetectionWorker> _logger;
    private readonly DomainEventBus? _eventBus;

    private readonly ConcurrentDictionary<string, DateTime> _lastCheck = new();

    public DriftDetectionWorker(
        SchemaScannerRegistry registry,
        SemiAutoBuilderService builder,
        EntityTypeRepository entities,
        NotificationService notifications,
        OntologySettings settings,
        ILogger<DriftDetectionWorker> logger,
        DomainEventBus? eventBus = null)
    {
        _registry = registry;
        _builder = builder;
        _entities = entities;
        _notifications = notifications;
        _settings = settings;
        _logger = logger;
        _eventBus = eventBus;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromHours(Math.Max(1, _settings.DriftCheckIntervalHours));
        _logger.LogInformation("漂移检测启动，间隔 {Interval}", interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken);
                await RunDriftCheckAsync(stoppingToken);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "漂移检测出错");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

    public async Task RunDriftCheckAsync(CancellationToken ct = default)
    {
        foreach (var source in _registry.ListDataSources())
        {
            if (!source.DriftScanEnabled) continue;

            try
            {
                var tables = await _registry.ScanWithFiltersAsync(source, ct);
                var views = source.ScanViews ? await _registry.ScanViewsWithFiltersAsync(source, ct) : [];
                var procedures = source.ScanProcedures ? await _registry.ScanProceduresWithFiltersAsync(source, ct) : [];
                var ontology = await _entities.GetAllAsync();
                var resultJson = await _builder.DetectDriftAsync(tables, views, procedures, ontology);
                var result = System.Text.Json.JsonSerializer.Deserialize<DriftResult>(resultJson);

                if (result?.DriftDetected == true)
                {
                    await _notifications.AddAsync(new Notification
                    {
                        Severity = "warning",
                        Category = "drift",
                        Message = $"数据源 '{source.Name}' 检测到概念漂移: {result.Summary}",
                        Detail = $"{result.Changes.Count} 处变更"
                    });
                    _logger.LogWarning("数据源 {Source} 漂移: {Summary}", source.Name, result.Summary);

                    _eventBus?.Publish(new DomainEvent
                    {
                        EventType = EventTypes.DriftDetected,
                        Payload = JsonSerializer.Serialize(new
                        {
                            datasource = source.Name,
                            summary = result.Summary,
                            changeCount = result.Changes.Count
                        }),
                        PublishedAt = DateTime.UtcNow
                    });
                }

                source.LastScanAt = DateTime.UtcNow;
                _lastCheck[source.Id] = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "扫描数据源 {Source} 失败", source.Name);
                await _notifications.AddAsync(new Notification
                {
                    Severity = "error",
                    Category = "drift",
                    Message = $"扫描数据源 '{source.Name}' 失败: {ex.Message}",
                    Detail = source.Provider
                });
            }
        }
    }
}
