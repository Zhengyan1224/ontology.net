using System.Reflection;
using System.Runtime.Loader;

namespace OntologyPlatform.SchemaScanner;

public class ScannerPluginLoader
{
    private readonly string _pluginDirectory;
    private readonly ILogger<ScannerPluginLoader> _logger;
    private readonly SchemaScannerRegistry _registry;
    private AssemblyLoadContext? _loadContext;
    private readonly List<string> _loadedAssemblies = [];

    public ScannerPluginLoader(string pluginDirectory, ILogger<ScannerPluginLoader> logger, SchemaScannerRegistry registry)
    {
        _pluginDirectory = pluginDirectory;
        _logger = logger;
        _registry = registry;
    }

    public void LoadPlugins()
    {
        if (!Directory.Exists(_pluginDirectory))
        {
            _logger.LogInformation("Plugin directory {Dir} does not exist, skipping plugin load", _pluginDirectory);
            return;
        }

        var dllFiles = Directory.GetFiles(_pluginDirectory, "*.dll");
        if (dllFiles.Length == 0)
        {
            _logger.LogInformation("No plugin DLLs found in {Dir}", _pluginDirectory);
            return;
        }

        _loadContext = new AssemblyLoadContext("ScannerPlugins", isCollectible: true);
        var loadedCount = 0;

        foreach (var dll in dllFiles)
        {
            try
            {
                var assembly = _loadContext.LoadFromAssemblyPath(dll);
                var pluginTypes = assembly.GetTypes()
                    .Where(t => typeof(IScannerPlugin).IsAssignableFrom(t) && !t.IsAbstract && !t.IsInterface)
                    .ToList();

                foreach (var pluginType in pluginTypes)
                {
                    if (Activator.CreateInstance(pluginType) is IScannerPlugin plugin)
                    {
                        var providerName = plugin.ProviderName;
                        if (_registry.SupportedProviders.Any(p => string.Equals(p, providerName, StringComparison.OrdinalIgnoreCase)))
                        {
                            _logger.LogWarning("Plugin provider {Provider} already registered, skipping duplicate", providerName);
                            continue;
                        }

                        var scanner = plugin.CreateScanner();
                        _registry.RegisterPluginScanner(providerName, scanner);
                        _loadedAssemblies.Add(dll);
                        loadedCount++;
                        _logger.LogInformation("Loaded plugin scanner: {Provider} from {Dll}", providerName, Path.GetFileName(dll));
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load plugin assembly {Dll}", Path.GetFileName(dll));
            }
        }

        _logger.LogInformation("Loaded {Count} scanner plugin(s)", loadedCount);
    }

    public void ReloadPlugins()
    {
        _registry.ClearPluginScanners();
        _loadedAssemblies.Clear();
        _loadContext?.Unload();
        _loadContext = null;
        LoadPlugins();
    }
}
