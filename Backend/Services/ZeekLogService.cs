using System.Globalization;

namespace Backend.Services;

public class ZeekLogService : BackgroundService
{
    private readonly string _logPath;
    private long _lastPosition = 0;
    private readonly Queue<Connection> _connections = new();
    private readonly object _lock = new();
    public event Func<List<Connection>, Task>? OnNewConnections;

    public ZeekLogService(IConfiguration configuration)
    {
        _logPath = configuration["Zeek:ConnLogPath"] ?? throw new Exception("Brak ścieżki do loga");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LoadInitialData();

        while (!stoppingToken.IsCancellationRequested)
        {
            await ReadNewLines();
            await Task.Delay(50, stoppingToken);
        }
    }

    public List<Connection> GetSnapshot()
    {
        Connection[] snapshot;

        lock (_lock)
        {
            snapshot = _connections.ToArray();
        }

        return snapshot.ToList();
    }

    private async Task ReadNewLines()
    {
        if (!File.Exists(_logPath)) return;

        try
        {
            using var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                
            lock (_lock)
            {
                if (fs.Length < _lastPosition)
                    _lastPosition = 0;
            }

            if (fs.Length == _lastPosition)
                return;

            fs.Seek(_lastPosition, SeekOrigin.Begin);

            using var reader = new StreamReader(fs);

            string? line;
            var newData = new List<Connection>();

            while ((line = reader.ReadLine()) != null)
            {
                var conn = ParseLine(line);
                if (conn != null)
                    newData.Add(conn);
            }

            lock (_lock)
            {
                _lastPosition = fs.Position;
            }

            if (newData.Count == 0) return;

            lock (_lock)
            {
                foreach (var conn in newData)
                {
                    _connections.Enqueue(conn);

                    if (_connections.Count > 5000)
                        _connections.Dequeue();
                }
            }

            if (OnNewConnections != null)
            {
                var handlers = OnNewConnections.GetInvocationList().Cast<Func<List<Connection>, Task>>();
                var tasks = handlers.Select(h => SafeInvoke(h, newData));

                await Task.WhenAll(tasks);
            }
        }
        catch
        {
        }
    }

    private void LoadInitialData()
    {
        if (!File.Exists(_logPath)) return;

        using var fs = new FileStream(_logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(fs);
        string? line;

        lock (_lock)
        {
            while ((line = reader.ReadLine()) != null)
            {
                var conn = ParseLine(line);
                if (conn != null)
                    _connections.Enqueue(conn);

                if (_connections.Count > 5000)
                    _connections.Dequeue();
            }
        }

        lock (_lock)
        {
            _lastPosition = fs.Position;
        }
    }

    private Connection? ParseLine(string line)
    {
        if (line.StartsWith("#")) return null;

        var parts = line.Split('\t');
        if (parts.Length < 9) return null;

        if (!double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out var ts))
            return null;

        return new Connection
        {
            Timestamp = DateTimeOffset.FromUnixTimeMilliseconds((long)(ts * 1000)).UtcDateTime,
            IngestedAt = DateTime.UtcNow,
            OrigIP = parts[2],
            RespIP = parts[4],
            Port = int.TryParse(parts[5], out var p) ? p : 0,
            Protocol = parts[6],
            Duration = double.TryParse(parts[8], NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0
        };
    }

    private async Task SafeInvoke(Func<List<Connection>, Task> handler, List<Connection> data)
    {
        try
        {
            await handler(data);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Handler error: {ex}");
        }
    }
}