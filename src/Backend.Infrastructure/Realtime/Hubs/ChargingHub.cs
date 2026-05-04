using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Realtime.Hubs;

[Authorize]
public class ChargingHub : Hub
{
    private readonly ILogger<ChargingHub> _logger;

    public ChargingHub(ILogger<ChargingHub> logger)
    {
        _logger = logger;
    }

    public override Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        _logger.LogInformation("SignalR client connected: ConnectionId={ConnId}, UserId={UserId}",
            Context.ConnectionId, userId);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("SignalR client disconnected: ConnectionId={ConnId}, Reason={Reason}",
            Context.ConnectionId, exception?.Message ?? "normal");
        return base.OnDisconnectedAsync(exception);
    }

    // App React Native gọi hàm này để đăng ký nhận telemetry của 1 phiên sạc cụ thể
    public async Task SubscribeToSession(string sessionId)
    {
        _logger.LogInformation("Client {ConnId} subscribed to session {SessionId}",
            Context.ConnectionId, sessionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
    }

    // Hủy đăng ký khi thoát màn hình sạc
    public async Task UnsubscribeFromSession(string sessionId)
    {
        _logger.LogInformation("Client {ConnId} unsubscribed from session {SessionId}",
            Context.ConnectionId, sessionId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);
    }
}