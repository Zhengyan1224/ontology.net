using System.Collections.Concurrent;
using System.Text.Json;

namespace OntologyPlatform.Services.Prompts;

public class PromptTemplateService : IDisposable
{
    private readonly string _templateDirectory;
    private readonly ILogger<PromptTemplateService> _logger;
    private readonly ConcurrentDictionary<string, List<PromptTemplate>> _templates = new();
    private readonly FileSystemWatcher? _watcher;
    private readonly object _reloadLock = new();
    private CancellationTokenSource _debounceCts = new();

    public PromptTemplateService(string templateDirectory, ILogger<PromptTemplateService> logger)
    {
        _templateDirectory = templateDirectory;
        _logger = logger;

        if (!Directory.Exists(templateDirectory))
        {
            _logger.LogWarning("Prompt template directory {Dir} does not exist, creating empty", templateDirectory);
            Directory.CreateDirectory(templateDirectory);
        }

        LoadAllTemplates();

        _watcher = new FileSystemWatcher(templateDirectory, "*.json")
        {
            EnableRaisingEvents = true,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName
        };
        _watcher.Changed += OnTemplateChanged;
        _watcher.Created += OnTemplateChanged;
        _watcher.Deleted += OnTemplateChanged;
        _watcher.Renamed += OnTemplateRenamed;
    }

    public PromptTemplate? GetTemplate(string name, int? version = null)
    {
        if (!_templates.TryGetValue(name, out var versions) || versions.Count == 0)
        {
            _logger.LogWarning("Prompt template '{Name}' not found", name);
            return null;
        }

        if (version.HasValue)
        {
            var match = versions.FirstOrDefault(t => t.Version == version.Value);
            if (match == null)
            {
                _logger.LogWarning("Prompt template '{Name}' version {Version} not found", name, version.Value);
                return null;
            }
            return match;
        }

        return versions.OrderByDescending(t => t.Version).First();
    }

    public string Render(PromptTemplate template, string question, string context, string? instanceData = null, string? liveQueryResults = null)
    {
        var user = template.User
            .Replace("{question}", question)
            .Replace("{context}", context)
            .Replace("{instance_data}", instanceData ?? "")
            .Replace("{live_query_results}", liveQueryResults ?? "");

        return user;
    }

    private void LoadAllTemplates()
    {
        var files = Directory.GetFiles(_templateDirectory, "*.json");
        _templates.Clear();

        foreach (var file in files)
        {
            try
            {
                var json = File.ReadAllText(file);
                var template = JsonSerializer.Deserialize<PromptTemplate>(json);
                if (template == null || string.IsNullOrEmpty(template.Name))
                {
                    _logger.LogWarning("Invalid template file: {File}", file);
                    continue;
                }

                var versions = _templates.GetOrAdd(template.Name, _ => []);
                lock (versions)
                {
                    versions.RemoveAll(t => t.Version == template.Version);
                    versions.Add(template);
                }

                _logger.LogInformation("Loaded prompt template '{Name}' v{Version} from {File}", template.Name, template.Version, file);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load template file: {File}", file);
            }
        }
    }

    private void OnTemplateChanged(object sender, FileSystemEventArgs e)
    {
        ScheduleReload();
    }

    private void OnTemplateRenamed(object sender, RenamedEventArgs e)
    {
        ScheduleReload();
    }

    private void ScheduleReload()
    {
        lock (_reloadLock)
        {
            _debounceCts.Cancel();
            _debounceCts.Dispose();
            _debounceCts = new CancellationTokenSource();
            _ = DebouncedReloadAsync(_debounceCts.Token);
        }
    }

    private async Task DebouncedReloadAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(500, ct);
            LoadAllTemplates();
        }
        catch (OperationCanceledException) { }
    }

    public void Dispose()
    {
        _watcher?.Dispose();
        _debounceCts.Cancel();
        _debounceCts.Dispose();
    }
}

public class PromptTemplate
{
    public string Name { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    public string System { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
}

public class PromptsConfig
{
    public string TemplateDirectory { get; set; } = "./prompts";
}
