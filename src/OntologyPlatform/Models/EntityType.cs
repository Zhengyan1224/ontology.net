namespace OntologyPlatform.Models;

public class EntityType
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Domain { get; set; }
    public List<EntityAttribute> Attributes { get; set; } = [];
    public string? ParentEntityType { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "active";
    public string? DataGroup { get; set; }
    public List<string> RelatedEntityTypes { get; set; } = [];
    public List<string> Rules { get; set; } = [];
}

public class EntityAttribute
{
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = "string";
    public string? Description { get; set; }
    public bool Required { get; set; }
    public System.Text.Json.JsonElement? DefaultValue { get; set; }
}
