using Backend.Application.Interfaces;
using Backend.Infrastructure.Realtime.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Backend.Infrastructure.Realtime;

public class ChargingHubContext : IChargingHubContext
{
    private readonly IHubContext<ChargingHub> _hubContext;

    public ChargingHubContext(IHubContext<ChargingHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendTelemetryToGroupAsync(string sessionId, object data, CancellationToken ct)
    {
        await _hubContext.Clients.Group(sessionId).SendAsync("ReceiveTelemetry", data, ct);
    }

    public async Task SendSessionEndedToGroupAsync(string sessionId, object data, CancellationToken ct)
    {
        await _hubContext.Clients.Group(sessionId).SendAsync("ReceiveSessionEnded", data, ct);
    }

    public async Task SendChargingStartBlockedToUserAsync(string userId, object data, CancellationToken ct)
    {
        await _hubContext.Clients.User(userId).SendAsync("ReceiveChargingStartBlocked", data, ct);
    }
}
