namespace OntologyPlatform.Services.Reasoning;

public class DepthProfileResolver
{
    private readonly ReasoningDepthConfig _config;

    public DepthProfileResolver(ReasoningDepthConfig config)
    {
        _config = config;
    }

    public DepthProfile Resolve(string? depth)
    {
        return (depth?.ToLowerInvariant()) switch
        {
            "fast" => new DepthProfile
            {
                Name = "fast",
                MaxEntities = _config.FastMaxEntities,
                DataFreshnessCap = _config.FastDataFreshnessCap,
                ModelTaskType = "reasoning",
                PromptTemplateSuffix = ""
            },
            "deep" => new DepthProfile
            {
                Name = "deep",
                MaxEntities = _config.DeepMaxEntities,
                DataFreshnessCap = 1.0,
                ModelTaskType = "reasoning",
                PromptTemplateSuffix = ""
            },
            _ => new DepthProfile
            {
                Name = "standard",
                MaxEntities = _config.StandardMaxEntities,
                DataFreshnessCap = 1.0,
                ModelTaskType = "reasoning",
                PromptTemplateSuffix = ""
            }
        };
    }
}

public class DepthProfile
{
    public string Name { get; set; } = "standard";
    public int MaxEntities { get; set; } = 20;
    public double DataFreshnessCap { get; set; } = 1.0;
    public string ModelTaskType { get; set; } = "reasoning";
    public string PromptTemplateSuffix { get; set; } = "";
}
