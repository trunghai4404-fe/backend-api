namespace Backend.Application.Interfaces;

public interface IChargingHubContext
{
    // Định nghĩa các phương thức gửi tin mà bạn cần
    Task SendTelemetryToGroupAsync(string sessionId, object data, CancellationToken ct);
    Task SendSessionEndedToGroupAsync(string sessionId, object data, CancellationToken ct);
    Task SendChargingStartBlockedToUserAsync(string userId, object data, CancellationToken ct);
}
