namespace OntologyPlatform.Models;

public class BusinessAction
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<ActionParam> InputParams { get; set; } = [];
    public string ConnectionType { get; set; } = "http_callback";
    public string? CallbackUrl { get; set; }
    public string Status { get; set; } = "active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ActionParam
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "string";
    public bool Required { get; set; }
    public string? Description { get; set; }
}
