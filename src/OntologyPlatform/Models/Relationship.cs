namespace OntologyPlatform.Models;

public class Relationship
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string SourceEntityType { get; set; } = string.Empty;
    public string TargetEntityType { get; set; } = string.Empty;
    public string? SourceLabel { get; set; }
    public string? TargetLabel { get; set; }
    public string? DataGroup { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "active";
}
