namespace Backend.Models;

public class ConnectionAggregated
{
    public string Key { get; set; } = string.Empty;
    public string OrigIP { get; set; } = string.Empty;
    public string RespIP { get; set; } = string.Empty;
    public int Port { get; set; }
    public string Protocol { get; set; } = string.Empty;
    public int Count { get; set; }
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
}