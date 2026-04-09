namespace Backend.Models;

public class NetworkKpi
{
    public double EPS { get; set; }
    public int ActiveHosts { get; set; }
    public int AlertsCount { get; set; }
    public string TopAttacker { get; set; } = "-";
}