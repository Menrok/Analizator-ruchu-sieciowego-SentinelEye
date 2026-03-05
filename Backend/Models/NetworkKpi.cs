namespace Backend.Models;

public class NetworkKpi
{
    public double EPS { get; set; }

    public int ActiveHosts { get; set; }

    public int InboundConnections { get; set; }
    public int OutboundConnections { get; set; }

    public double ExternalTrafficPercent { get; set; }

    public string TopTalker { get; set; } = "-";
    public int TopPort { get; set; }

    public int AlertsHigh { get; set; }
    public int AlertsMedium { get; set; }
    public int AlertsLow { get; set; }
    public int AlertsCritical { get; set; }
}