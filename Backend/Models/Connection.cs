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
}