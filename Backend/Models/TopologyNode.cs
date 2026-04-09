namespace Backend.Models;

public class TopologyNode
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public object Color { get; set; } = new();
}