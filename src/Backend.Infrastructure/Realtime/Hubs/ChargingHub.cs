using Microsoft.AspNetCore.SignalR;

namespace Backend.Infrastructure.Realtime.Hubs;

public class ChargingHub : Hub
{
    // Người dùng (App Flutter) gọi hàm này để đăng ký nhận tin của 1 phiên sạc cụ thể
    public async Task SubscribeToSession(string sessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
    }

    // Hủy đăng ký khi thoát màn hình sạc
    public async Task UnsubscribeFromSession(string sessionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, sessionId);
    }
}