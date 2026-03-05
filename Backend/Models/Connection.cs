using Backend.Enums;

namespace Backend.Models;

public class Connection
{
    public string OrigIP { get; set; } = string.Empty;
    public string RespIP { get; set; } = string.Empty;

    public int Port { get; set; }
    public string Protocol { get; set; } = string.Empty;
    public double Duration { get; set; }

    public DateTime Timestamp { get; set; }
    public DateTime IngestedAt { get; set; }

    public TrafficType TrafficType { get; set; } = TrafficType.Internal;

    public RiskLevel RiskLevel { get; set; } = RiskLevel.Normal;
    public bool IsThreat { get; set; }

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    public double? OrigLatitude { get; set; }
    public double? OrigLongitude { get; set; }

    public string RiskLabel => RiskLevel switch
    {
        RiskLevel.High => "🔴 Wysokie ryzyko",
        RiskLevel.Medium => "🟠 Średnie ryzyko",
        RiskLevel.Low => "🟢 Niskie ryzyko",
        _ => "⚪ Brak zagrożenia"
    };

    public string RiskClass => RiskLevel switch
    {
        RiskLevel.High => "risk-high",
        RiskLevel.Medium => "risk-medium",
        RiskLevel.Low => "risk-low",
        _ => "risk-normal"
    };
}
