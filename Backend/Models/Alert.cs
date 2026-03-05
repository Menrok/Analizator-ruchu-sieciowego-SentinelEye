using Backend.Enums;

namespace Backend.Models;

public class Alert
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Type { get; set; } = string.Empty;
    public string SourceIP { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; }
    public DateTime IngestedAt { get; set; }
    public DateTime LastUpdated { get; set; }

    public bool IsActive { get; set; } = true;
    public int Count { get; set; } = 1;

    public AlertSeverity Severity { get; set; } = AlertSeverity.Low;
    public string SeverityColor => Severity switch
    {
        AlertSeverity.Critical => "#ff0000",
        AlertSeverity.High => "#ff4d4d",
        AlertSeverity.Medium => "#ffa500",
        AlertSeverity.Low => "#ffff00",
        _ => "#38bdf8"
    };

    public bool IsRead { get; set; } = false;
    public string SeverityCssClass => Severity switch
    {
        AlertSeverity.Critical => "severity-critical",
        AlertSeverity.High => "severity-high",
        AlertSeverity.Medium => "severity-medium",
        AlertSeverity.Low => "severity-low",
        _ => "severity-low"
    };
}