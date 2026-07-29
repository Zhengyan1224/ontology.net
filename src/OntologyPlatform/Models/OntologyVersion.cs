namespace OntologyPlatform.Models;

public class OntologyVersion
{
    public string VersionTag { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SnapshotJson { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class VersionDiff
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string FromVersion { get; set; } = string.Empty;
    public string ToVersion { get; set; } = string.Empty;
    public List<ChangeRecord> Changes { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ChangeRecord
{
    public string Operation { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? Detail { get; set; }
}
