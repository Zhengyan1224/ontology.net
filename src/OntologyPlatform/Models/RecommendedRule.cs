namespace OntologyPlatform.Models;

public record RecommendedRule
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Condition { get; init; } = string.Empty;
    public string Action { get; init; } = string.Empty;
    public int Priority { get; init; } = 100;
    public string Explanation { get; init; } = string.Empty;
}
