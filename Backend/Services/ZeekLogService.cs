using Backend.Models;
using Backend.Hubs;
using Backend.Enums;
using System.Globalization;
using Microsoft.AspNetCore.SignalR;

namespace Backend.Services;

public class ZeekLogService : BackgroundService
{
    private readonly string _logPath;
    private readonly IHubContext<ConnectionHub> _hubContext;
    private readonly ZeekNoticeService _noticeService;
    private readonly GeoIpService _geoService;
    private readonly KpiService _kpiService;
    private long _lastPosition = 0;
    private readonly object _lock = new();
    private readonly List<Connection> _allConnections = new();
    private readonly Queue<DateTime> _eventTimestamps = new();
    private NetworkKpi _currentKpi = new();

    public ZeekLogService(IHubContext<ConnectionHub> hubContext, ZeekNoticeService noticeService, GeoIpService geoService, KpiService kpiService, IConfiguration configuration)
    {
        _hubContext = hubContext;
        _noticeService = noticeService;
        _geoService = geoService;
        _kpiService = kpiService;

        var path = configuration["Zeek:ConnLogPath"];

        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("Zeek:ConnLogPath not configured.");

        _logPath = path;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await LoadInitialData();

        while (!stoppingToken.IsCancellationRequested)
        {
            await ReadNewLines();
            await Task.Delay(300, stoppingToken);
        }
    }

    public Task<List<Connection>> GetConnections()
    {
        lock (_lock)
        {
            return Task.FromResult(_allConnections.OrderByDescending(c => c.IngestedAt).ToList());
        }
    }

    private async Task ReadNewLines()
    {
        if (!File.Exists(_logPath))
            return;

        var newConnections = new List<Connection>();
        long newPosition;

        try
        {
            using var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

            lock (_lock)
            {
                if (fs.Length < _lastPosition)
                    _lastPosition = 0;

                if (fs.Length == _lastPosition)
                    return;

                fs.Seek(_lastPosition, SeekOrigin.Begin);
            }

            using var reader = new StreamReader(fs);

            string? line;

            while ((line = reader.ReadLine()) != null)
            {
                if (line.StartsWith("#"))
                    continue;

                var parts = line.Split('\t');
                if (parts.Length < 9)
                    continue;

                if (!double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out var ts))
                    continue;

                var timestamp = DateTimeOffset.FromUnixTimeMilliseconds((long)(ts * 1000)).UtcDateTime;
                var origIp = parts[2];
                var respIp = parts[4];

                newConnections.Add(new Connection
                {
                    Timestamp = timestamp,
                    IngestedAt = DateTime.UtcNow,
                    OrigIP = origIp,
                    RespIP = respIp,
                    Port = int.TryParse(parts[5], out var p) ? p : 0,
                    Protocol = parts[6],
                    Duration = double.TryParse(parts[8], NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0,
                    TrafficType = Classify(origIp, respIp)
                });
            }

            newPosition = fs.Position;
        }
        catch (IOException)
        {
            return;
        }

        if (!newConnections.Any())
            return;

        lock (_lock)
        {
            _lastPosition = newPosition;
        }

        await _geoService.EnrichAsync(newConnections);

        CorrelateWithAlerts(newConnections);

        lock (_lock)
        {
            _allConnections.AddRange(newConnections);

            const int maxRecords = 5000;

            if (_allConnections.Count > maxRecords)
                _allConnections.RemoveRange(0, _allConnections.Count - maxRecords);
        }

        await UpdateKpi();
        await _hubContext.Clients.All.SendAsync("ReceiveConnectionBatch", newConnections);
    }

    private void CorrelateWithAlerts(List<Connection> connections)
    {
        var activeAlerts = _noticeService.GetActiveAlerts();
        var alertMap = activeAlerts.ToDictionary(a => a.SourceIP, a => a);

        foreach (var conn in connections)
        {
            if (alertMap.TryGetValue(conn.OrigIP, out var alert) ||
                alertMap.TryGetValue(conn.RespIP, out alert))
            {
                conn.IsThreat = true;
                conn.RiskLevel = (RiskLevel)alert.Severity;
            }
        }
    }

    private async Task UpdateKpi()
    {
        var now = DateTime.UtcNow;

        _eventTimestamps.Enqueue(now);

        while (_eventTimestamps.Count > 0 && (now - _eventTimestamps.Peek()).TotalSeconds > 1)
        {
            _eventTimestamps.Dequeue();
        }

        double eps = _eventTimestamps.Count;

        List<Connection> snapshot;

        lock (_lock)
        {
            snapshot = _allConnections.ToList();
        }

        var alerts = _noticeService.GetActiveAlerts();

        var kpi = _kpiService.Calculate(snapshot, alerts, eps);

        _currentKpi = kpi;

        await _hubContext.Clients.All.SendAsync("ReceiveKpiUpdate", kpi);
    }

    private async Task LoadInitialData()
    {
        if (!File.Exists(_logPath))
            return;

        var connections = new List<Connection>();

        using var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        using var reader = new StreamReader(fs);

        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            if (line.StartsWith("#"))
                continue;

            var parts = line.Split('\t');

            if (parts.Length < 9)
                continue;

            if (!double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out var ts))
                continue;

            var timestamp = DateTimeOffset.FromUnixTimeMilliseconds((long)(ts * 1000)).UtcDateTime;

            var origIp = parts[2];
            var respIp = parts[4];

            connections.Add(new Connection
            {
                Timestamp = timestamp,
                IngestedAt = DateTime.UtcNow,
                OrigIP = origIp,
                RespIP = respIp,
                Port = int.TryParse(parts[5], out var p) ? p : 0,
                Protocol = parts[6],
                Duration = double.TryParse(parts[8], NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0,
                TrafficType = Classify(origIp, respIp)
            });
        }

        _lastPosition = fs.Position;

        await _geoService.EnrichAsync(connections);

        lock (_lock)
        {
            _allConnections.AddRange(connections);
        }
    }
    
    private TrafficType Classify(string origIp, string respIp)
    {
        bool origPrivate = IsPrivateIp(origIp);
        bool respPrivate = IsPrivateIp(respIp);

        if (origPrivate && respPrivate)
            return TrafficType.Internal;

        if (origPrivate && !respPrivate)
            return TrafficType.Outbound;

        if (!origPrivate && respPrivate)
            return TrafficType.Inbound;

        return TrafficType.External;
    }

    private bool IsPrivateIp(string ip)
    {
        if (!System.Net.IPAddress.TryParse(ip, out var address))
            return false;

        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();

            if (bytes[0] == 10)
                return true;

            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                return true;

            if (bytes[0] == 192 && bytes[1] == 168)
                return true;

            if (bytes[0] == 127)
                return true;
        }

        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
        {
            if (address.IsIPv6LinkLocal) return true;
            if (address.IsIPv6SiteLocal) return true;

            var bytes = address.GetAddressBytes();

            if ((bytes[0] & 0xFE) == 0xFC)
                return true;
        }

        return false;
    }

    public async Task<PagedResult<Connection>> GetPagedConnections(ConnectionQuery query)
    {
        var data = await GetConnections();

        if (!string.IsNullOrWhiteSpace(query.Ip)) data = data.Where(c =>
                c.OrigIP.Contains(query.Ip, StringComparison.OrdinalIgnoreCase) || c.RespIP.Contains(query.Ip, StringComparison.OrdinalIgnoreCase)).ToList();

        if (!string.IsNullOrWhiteSpace(query.Protocol))
            data = data.Where(c => c.Protocol.Equals(query.Protocol, StringComparison.OrdinalIgnoreCase)).ToList();

        if (query.Port.HasValue)
            data = data.Where(c => c.Port == query.Port.Value).ToList();

        data = data.OrderByDescending(c => c.Timestamp).ToList();

        var totalCount = data.Count;
        var items = data .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();

        return new PagedResult<Connection>
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
        };
    }

    public NetworkKpi GetCurrentKpi()
    {
        return _currentKpi;
    }

    public IEnumerable<object> GetTopTalkers()
    {
        List<Connection> snapshot;

        lock (_lock)
        {
            snapshot = _allConnections.ToList();
        }

        return snapshot.GroupBy(c => c.OrigIP).Select(g => new
            {
                Ip = g.Key,
                Count = g.Count()
            }).OrderByDescending(x => x.Count).Take(10).ToList();
    }
}
