using System.Globalization;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Backend.Hubs;
using Backend.Models;
using Backend.Enums;

namespace Backend.Services;

public class ZeekNoticeService : BackgroundService
{
    private readonly string _noticePath;
    private readonly IHubContext<ConnectionHub> _hub;
    private readonly ConcurrentDictionary<string, Alert> _activeAlerts = new();
    private long _lastPosition = 0;

    public ZeekNoticeService(IHubContext<ConnectionHub> hub, IConfiguration configuration)
    {
        _hub = hub;

        var path = configuration["Zeek:NoticeLogPath"];

        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("Zeek:NoticeLogPath not configured.");

        _noticePath = path;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ReadNewNotices();
            await Task.Delay(500, stoppingToken);
        }
    }

    private async Task ReadNewNotices()
    {
        if (!File.Exists(_noticePath))
            return;

        using var fs = new FileStream(_noticePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        if (fs.Length < _lastPosition)
            _lastPosition = 0;

        if (fs.Length == _lastPosition)
            return;

        fs.Seek(_lastPosition, SeekOrigin.Begin);
        using var reader = new StreamReader(fs);

        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            if (line.StartsWith("#"))
                continue;

            var parts = line.Split('\t');

            if (parts.Length < 12)
                continue;

            if (!double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out var ts))
                continue;

            var timestamp = DateTimeOffset.FromUnixTimeSeconds((long)ts).UtcDateTime;

            var sourceIp = parts[2];
            var noteType = parts[10];
            var message = parts[11];
            var key = $"{sourceIp}_{noteType}";

            var alert = _activeAlerts.AddOrUpdate(key,
                _ => new Alert
                {
                    Type = noteType,
                    SourceIP = sourceIp,
                    Description = message,
                    Timestamp = timestamp,
                    IngestedAt = DateTime.UtcNow,
                    LastUpdated = DateTime.UtcNow,
                    Severity = MapSeverity(noteType),
                    IsActive = true,
                    Count = 1
                },
                (_, existing) =>
                {
                    existing.Count++;
                    existing.LastUpdated = DateTime.UtcNow;
                    existing.Description = message;
                    return existing;
                });

                await _hub.Clients.All.SendAsync("ReceiveAlertUpdate", new
                {
                    Alert = alert,
                    UnreadCount = GetUnreadCount()
                });        
            }

        _lastPosition = fs.Position;
    }

    private AlertSeverity MapSeverity(string noteType)
    {
        if (noteType.Contains("Scan", StringComparison.OrdinalIgnoreCase))
            return AlertSeverity.Medium;

        if (noteType.Contains("Brute", StringComparison.OrdinalIgnoreCase) ||
            noteType.Contains("Exploit", StringComparison.OrdinalIgnoreCase))
            return AlertSeverity.High;

        if (noteType.Contains("Critical", StringComparison.OrdinalIgnoreCase))
            return AlertSeverity.Critical;

        return AlertSeverity.Low;
    }

    public List<Alert> GetActiveAlerts()
    {
        return _activeAlerts.Values.Where(a => a.IsActive).ToList();
    }

    public int GetUnreadCount()
    {
        return _activeAlerts.Values.Count(a => !a.IsRead && a.IsActive);
    }

    public void MarkAsRead(Guid id)
    {
        var alert = _activeAlerts.Values.FirstOrDefault(a => a.Id == id);

        if (alert != null)
            alert.IsRead = true;
    }

    public IEnumerable<Alert> GetAlerts()
    {
        return _activeAlerts.Values.OrderByDescending(a => a.Timestamp).ToList();
    }
}