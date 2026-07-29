namespace OntologyPlatform.Models;

public class CacheEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string QuestionHash { get; set; } = string.Empty;
    public string ResponseJson { get; set; } = string.Empty;
    public List<float> Embedding { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int TtlHours { get; set; } = 24;

    public bool IsExpired => CreatedAt.AddHours(TtlHours) < DateTime.UtcNow;
}
