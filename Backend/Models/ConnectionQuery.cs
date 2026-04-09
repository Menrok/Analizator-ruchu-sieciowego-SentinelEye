using System.ComponentModel.DataAnnotations;

namespace Backend.Models;

public class ConnectionQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;
    
    [Range(1, 1000)]
    public int PageSize { get; set; } = 100;
    public string? Ip { get; set; }
    public string? Protocol { get; set; }
    public int? Port { get; set; }
}