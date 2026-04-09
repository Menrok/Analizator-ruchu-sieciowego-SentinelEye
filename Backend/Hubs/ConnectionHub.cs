using Microsoft.AspNetCore.SignalR;

namespace Backend.Hubs;

public class ConnectionHub : Hub
{
    private readonly ZeekLogService _logService;
    private readonly ZeekNoticeService _noticeService;
    private readonly KpiService _kpiService;

    public ConnectionHub(ZeekLogService logService, ZeekNoticeService noticeService, KpiService kpiService)
    {
        _logService = logService;
        _noticeService = noticeService;
        _kpiService = kpiService;
    }

    public override async Task OnConnectedAsync()
    {
        var snapshot = _logService.GetSnapshot();
        var alerts = _noticeService.GetActiveAlerts();
        var kpi = _kpiService.Calculate(snapshot, alerts);

        await Clients.Caller.SendAsync("ReceiveConnections", snapshot);
        await Clients.Caller.SendAsync("ReceiveAlerts", alerts);
        await Clients.Caller.SendAsync("ReceiveKpi", kpi);
        await Clients.Caller.SendAsync("ReceiveAlertCount", _noticeService.GetUnreadCount());

        await base.OnConnectedAsync();
    }
}