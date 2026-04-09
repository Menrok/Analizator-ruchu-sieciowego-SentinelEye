using Microsoft.AspNetCore.SignalR;

namespace Backend.Services;

public class DashboardService : BackgroundService
{
    private readonly ZeekLogService _logService;
    private readonly ZeekNoticeService _noticeService;
    private readonly KpiService _kpiService;
    private readonly TopologyService _topologyService;
    private readonly IHubContext<ConnectionHub> _hub;
    private readonly Dictionary<string, ConnectionAggregated> _aggregates = new();
    private readonly object _aggLock = new();

    public DashboardService(ZeekLogService logService, ZeekNoticeService noticeService, KpiService kpiService, TopologyService topologyService, IHubContext<ConnectionHub> hub)
    {
        _logService = logService;
        _noticeService = noticeService;
        _kpiService = kpiService;
        _topologyService = topologyService;
        _hub = hub;

        _logService.OnNewConnections += OnNewConnectionsAsync;
    }

    private async Task OnNewConnectionsAsync(List<Connection> connections)
    {
        var now = DateTime.UtcNow;

        lock (_aggLock)
        {
            foreach (var c in connections)
            {
                var key = $"{c.OrigIP}-{c.RespIP}-{c.Port}-{c.Protocol}";

                if (!_aggregates.TryGetValue(key, out var agg))
                {
                    agg = new ConnectionAggregated
                    {
                        Key = key,
                        OrigIP = c.OrigIP,
                        RespIP = c.RespIP,
                        Port = c.Port,
                        Protocol = c.Protocol,
                        FirstSeen = now,
                        LastSeen = now,
                        Count = 0
                    };

                    _aggregates[key] = agg;
                }

                agg.Count++;
                agg.LastSeen = now;
            }

            var cutoff = now.AddMinutes(-5);
            var oldKeys = _aggregates.Where(x => x.Value.LastSeen < cutoff).Select(x => x.Key).ToList();

            foreach (var key in oldKeys)
                _aggregates.Remove(key);
        }

        List<ConnectionAggregated> snapshot;

        lock (_aggLock)
        {
            snapshot = _aggregates.Values.OrderByDescending(x => x.LastSeen).Take(100).ToList();
        }

        await _hub.Clients.All.SendAsync("ReceiveConnectionsAggregated", snapshot);

        var allConnections = _logService.GetSnapshot();
        var alerts = _noticeService.GetActiveAlerts();
        var kpi = _kpiService.Calculate(allConnections, alerts);
        var graph = _topologyService.Build(snapshot);

        await _hub.Clients.All.SendAsync("ReceiveTopology", graph);
        await _hub.Clients.All.SendAsync("ReceiveKpi", kpi);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    public override void Dispose()
    {
        _logService.OnNewConnections -= OnNewConnectionsAsync;
        base.Dispose();
    }
}