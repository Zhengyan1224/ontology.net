using OntologyPlatform.SchemaScanner;
using OntologyPlatform.Services.Prompts;

namespace OntologyPlatform;

public class OntologyConfig
{
    public Neo4jConfig Neo4j { get; set; } = new();
    public LlmConfig Llm { get; set; } = new();
    public EmbeddingConfig Embedding { get; set; } = new();
    public AuditConfig Audit { get; set; } = new();
    public OntologySettings Ontology { get; set; } = new();
    public DataSourcesConfig DataSources { get; set; } = new();
    public CallbacksConfig Callbacks { get; set; } = new();
    public McpEventsConfig McpEvents { get; set; } = new();
    public PromptsConfig Prompts { get; set; } = new();
    public ModelRouterConfig ModelRouter { get; set; } = new();
    public SemanticCacheConfig SemanticCache { get; set; } = new();
    public ReasoningDepthConfig ReasoningDepth { get; set; } = new();
}

public class Neo4jConfig
{
    public string Uri { get; set; } = "bolt://localhost:7687";
    public string Username { get; set; } = "neo4j";
    public string Password { get; set; } = "password";
}

public class LlmConfig
{
    public string Provider { get; set; } = "openai";
    public string ApiKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4o";
}

public class EmbeddingConfig
{
    public string Provider { get; set; } = "openai";
    public string ApiKey { get; set; } = string.Empty;
    public string Endpoint { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "text-embedding-3-small";
}

public class AuditConfig
{
    public string StoragePath { get; set; } = "./audit_logs";
    public string Format { get; set; } = "jsonl";
}

public class OntologySettings
{
    public double ConfidenceThreshold { get; set; } = 0.7;
    public int DriftCheckIntervalHours { get; set; } = 24;
    public int CallbackRetryCount { get; set; } = 3;
    public int CallbackRetryDelayMs { get; set; } = 2000;
}

public class DataSourcesConfig
{
    public List<DataSourceConfig> Sources { get; set; } = [];
    public string? PluginDirectory { get; set; } = "./scanner-plugins";
}

public class McpEventsConfig
{
    public int SubscriptionTtlHours { get; set; } = 24;
    public int MaxBatchConcurrency { get; set; } = 5;
    public int BatchTimeoutSeconds { get; set; } = 60;
    public int DeliveryLatencyTargetMs { get; set; } = 500;
}

public class CallbacksConfig
{
    public string? DefaultCallbackUrl { get; set; }
    public List<CallbackTarget> Targets { get; set; } = [];
}

public class CallbackTarget
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? AuthHeader { get; set; }
    public List<string> SubscribedActions { get; set; } = [];
}

public class ModelRouterConfig
{
    public string Classification { get; set; } = "gpt-4o-mini";
    public string ReasoningFast { get; set; } = "gpt-4o-mini";
    public string ReasoningStandard { get; set; } = "gpt-4o";
    public string ReasoningDeep { get; set; } = "o1-preview";
    public string Extraction { get; set; } = "gpt-4o-mini";
    public string Embedding { get; set; } = "text-embedding-3-small";
    public string FallbackModel { get; set; } = "gpt-4o";
}

public class SemanticCacheConfig
{
    public double Threshold { get; set; } = 0.95;
    public int DefaultTtlHours { get; set; } = 24;
}

public class ReasoningDepthConfig
{
    public int FastMaxEntities { get; set; } = 5;
    public int StandardMaxEntities { get; set; } = 20;
    public int DeepMaxEntities { get; set; } = 50;
    public double FastDataFreshnessCap { get; set; } = 0.8;
}
