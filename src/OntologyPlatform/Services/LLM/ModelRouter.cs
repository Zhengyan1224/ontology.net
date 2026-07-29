namespace OntologyPlatform.Services.LLM;

public class ModelRouter
{
    private readonly ModelRouterConfig _config;

    public ModelRouter(ModelRouterConfig config)
    {
        _config = config;
    }

    public string Resolve(string taskType, string? depth = null)
    {
        return (taskType, depth?.ToLowerInvariant()) switch
        {
            ("classification", _) => _config.Classification,
            ("reasoning", "fast") => _config.ReasoningFast,
            ("reasoning", "standard" or null) => _config.ReasoningStandard,
            ("reasoning", "deep") => _config.ReasoningDeep,
            ("extraction", _) => _config.Extraction,
            ("embedding", _) => _config.Embedding,
            _ => _config.FallbackModel
        };
    }
}
