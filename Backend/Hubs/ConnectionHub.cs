using Microsoft.AspNetCore.SignalR;
using Backend.Models;

namespace Backend.Hubs;

public class ConnectionHub : Hub
{
    public async Task SendConnection(Connection connection)
    {
        await Clients.All.SendAsync("ReceiveConnection", connection);
    }
}
