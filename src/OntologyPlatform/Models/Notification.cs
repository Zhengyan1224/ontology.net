namespace OntologyPlatform.Models;

public class Notification
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Severity { get; set; } = "info";
    public string Category { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string? ActionLink { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool Read { get; set; }
}
