using System.Globalization;
using System.Collections.Concurrent;

namespace Backend.Services;

public class ZeekNoticeService : BackgroundService
{
    private readonly string _noticePath;
    private readonly ConcurrentDictionary<string, Alert> _activeAlerts = new();
    private long _lastPosition = 0;

    public ZeekNoticeService(IConfiguration configuration)
    {
        _noticePath = configuration["Zeek:NoticeLogPath"] ?? throw new Exception("Brak ścieżki do notice.log");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            ReadNewNotices();
            await Task.Delay(500, stoppingToken);
        }
    }

    private void ReadNewNotices()
    {
        if (!File.Exists(_noticePath))
            return;

        try
        {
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
                var alert = ParseLine(line);
                if (alert == null)
                    continue;

                var key = $"{alert.SourceIP}_{alert.Type}";

                _activeAlerts.AddOrUpdate(key, _ => alert, (_, existing) =>
                    {
                        existing.Count++;
                        existing.LastUpdated = DateTime.UtcNow;
                        existing.Description = alert.Description;
                        return existing;
                    });
            }

            _lastPosition = fs.Position;

            TrimOldAlerts();
        }
        catch
        {
        }
    }

private Alert? ParseLine(string line)
{
    if (line.StartsWith("#"))
        return null;

    var parts = line.Split('\t');
    if (parts.Length < 12)
        return null;

    if (!double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out var ts))
        return null;

    var timestamp = DateTimeOffset.FromUnixTimeSeconds((long)ts).UtcDateTime;

    return new Alert
    {
        Type = parts[10],
        SourceIP = parts[2],
        Description = parts[11],
        Timestamp = timestamp,
        LastUpdated = DateTime.UtcNow,
        Count = 1
    };
}

    private void TrimOldAlerts()
    {
        if (_activeAlerts.Count <= 5000)
            return;

        var oldest = _activeAlerts.OrderBy(a => a.Value.Timestamp).Take(_activeAlerts.Count - 5000).ToList();

        foreach (var item in oldest)
        {
            _activeAlerts.TryRemove(item.Key, out _);
        }
    }

    public List<Alert> GetActiveAlerts() => _activeAlerts.Values.Where(a => a.IsActive).ToList();

    public int GetUnreadCount() => _activeAlerts.Values.Count(a => !a.IsRead && a.IsActive);

    public List<Alert> GetAll() => _activeAlerts.Values.OrderByDescending(a => a.Timestamp).ToList();

    public void MarkAsRead(Guid id)
    {
        var alert = _activeAlerts.Values.FirstOrDefault(a => a.Id == id);

        if (alert != null)
            alert.IsRead = true;
    }
}