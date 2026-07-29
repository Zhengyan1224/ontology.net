using System.Text.Json;

namespace OntologyPlatform.Models;

public class BusinessRule
{
    public string Name { get; set; } = string.Empty;
    public string ConditionNl { get; set; } = string.Empty;
    public JsonElement? ConditionStructured { get; set; }
    public string ActionNl { get; set; } = string.Empty;
    public JsonElement? ActionStructured { get; set; }
    public List<string> AppliesToEntityTypes { get; set; } = [];
    public int Priority { get; set; } = 100;
    public string State { get; set; } = "draft";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
