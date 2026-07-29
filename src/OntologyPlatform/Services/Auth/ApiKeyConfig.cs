namespace OntologyPlatform.Services.Auth;

public record ApiKeyConfig
{
    public List<string> Keys { get; init; } = [];
}
