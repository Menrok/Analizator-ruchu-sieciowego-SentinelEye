using Backend.Models;
using Backend.Enums;

namespace Backend.Services;

public class KpiService
{
    private readonly int _windowMinutes;

    public KpiService(IConfiguration configuration)
    {
        var value = configuration["MonitorSettings:KpiWindowMinutes"];

        if (!int.TryParse(value, out _windowMinutes))
            _windowMinutes = 5;
    }

    public NetworkKpi Calculate(List<Connection> allConnections, List<Alert> activeAlerts, double eps)
    {
        var now = DateTime.UtcNow;
        var windowStart = now.AddMinutes(-_windowMinutes);
        var snapshot = allConnections.Where(c => c.Timestamp >= windowStart).ToList();
        var activeHosts = snapshot.Select(c => c.OrigIP).Union(snapshot.Select(c => c.RespIP)).Distinct().Count();
        var inbound = snapshot.Count(c => c.TrafficType == TrafficType.Inbound);
        var outbound = snapshot.Count(c => c.TrafficType == TrafficType.Outbound);

        int total = snapshot.Count;
        int external = snapshot.Count(c => c.TrafficType == TrafficType.Inbound || c.TrafficType == TrafficType.Outbound);
        double externalPercent = total == 0 ? 0 : Math.Round((double)external / total * 100, 1);
        
        var topTalker = snapshot.GroupBy(c => c.OrigIP).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key ?? "-";
        var topPort = snapshot.GroupBy(c => c.Port).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key ?? 0;

        return new NetworkKpi
        {
            EPS = eps,
            ActiveHosts = activeHosts,
            InboundConnections = inbound,
            OutboundConnections = outbound,
            ExternalTrafficPercent = externalPercent,
            TopTalker = topTalker,
            TopPort = topPort,
            AlertsHigh = activeAlerts.Count(a => a.Severity == AlertSeverity.High),
            AlertsMedium = activeAlerts.Count(a => a.Severity == AlertSeverity.Medium),
            AlertsLow = activeAlerts.Count(a => a.Severity == AlertSeverity.Low),
            AlertsCritical = activeAlerts.Count(a => a.Severity == AlertSeverity.Critical)
        };
    }
}