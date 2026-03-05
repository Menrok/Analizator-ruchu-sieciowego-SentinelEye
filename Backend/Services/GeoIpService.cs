using Backend.Models;
using MaxMind.GeoIP2;
using MaxMind.GeoIP2.Exceptions;
using System.Collections.Concurrent;
using System.Net;

namespace Backend.Services;

public class GeoIpService : IDisposable
{
    private readonly DatabaseReader _reader;
    private static readonly ConcurrentDictionary<string, (double lat, double lon)> _cache = new();

    public GeoIpService(IConfiguration configuration)
    {
        var relativePath = configuration["GeoIP:DatabasePath"];

        if (string.IsNullOrWhiteSpace(relativePath))
            throw new InvalidOperationException("GeoIP:DatabasePath not configured.");

        var dbPath = Path.Combine(AppContext.BaseDirectory, relativePath);
        
        if (!File.Exists(dbPath))
            throw new FileNotFoundException("GeoLite2 database not found", dbPath);

        _reader = new DatabaseReader(dbPath);
    }

    public Task EnrichAsync(List<Connection> connections)
    {
        var uniqueIps = connections.SelectMany(c => new[] { c.RespIP, c.OrigIP }).Distinct().Where(ip => 
            !_cache.ContainsKey(ip) && !IsPrivateIp(ip) && !IsMulticast(ip)).ToList();

        foreach (var ip in uniqueIps)
        {
            try
            {
                var response = _reader.City(IPAddress.Parse(ip));

                if (response?.Location?.Latitude != null &&
                    response?.Location?.Longitude != null)
                {
                    _cache.TryAdd(ip, ( response.Location.Latitude.Value, response.Location.Longitude.Value ));
                }
            }
            catch (AddressNotFoundException)
            {
            }
            catch
            {
            }
        }

        foreach (var conn in connections)
        {
            if (_cache.TryGetValue(conn.RespIP, out var geo))
            {
                conn.Latitude = geo.lat;
                conn.Longitude = geo.lon;
            }

            if (_cache.TryGetValue(conn.OrigIP, out var origGeo))
            {
                conn.OrigLatitude = origGeo.lat;
                conn.OrigLongitude = origGeo.lon;
            }
        }

        return Task.CompletedTask;
    }

    private bool IsPrivateIp(string ip)
    {
        if (!IPAddress.TryParse(ip, out var address))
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
        }

        if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal)
            return true;

        return false;
    }

    private bool IsMulticast(string ip)
    {
        if (!IPAddress.TryParse(ip, out var address))
            return false;

        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            var firstByte = address.GetAddressBytes()[0];
            return firstByte >= 224 && firstByte <= 239;
        }

        return false;
    }

    public void Dispose() => _reader?.Dispose();
}