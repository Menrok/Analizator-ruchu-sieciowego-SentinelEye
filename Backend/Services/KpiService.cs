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

    public NetworkKpi Calculate(IEnumerable<Connection> allConnections, IEnumerable<Alert> activeAlerts)
    {
        var now = DateTime.UtcNow;
        var lastSecond = now.AddSeconds(-1);
        var alertWindow = now.AddMinutes(-_windowMinutes);        
        double eps = allConnections.Count(c => c.Timestamp >= lastSecond);
        var recentAlerts = activeAlerts.Where(a => a.Timestamp >= alertWindow && a.IsActive).ToList();       
        var activeWindow = now.AddSeconds(-10);
        var activeHosts = allConnections.Where(c => c.Timestamp >= activeWindow).SelectMany(c => new[] { c.OrigIP, c.RespIP }).Distinct().Count();
        var alertsCount = recentAlerts.Count;
        var topAttacker = recentAlerts.GroupBy(a => a.SourceIP).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key ?? "-";

        return new NetworkKpi
        {
            EPS = eps,
            ActiveHosts = activeHosts,
            AlertsCount = alertsCount,
            TopAttacker = topAttacker
        };
    }
}