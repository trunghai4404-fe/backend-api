namespace Backend.Application.Interfaces;

public interface IPushNotificationService
{
    Task SendPushAsync(IEnumerable<string> tokens, string title, string body, string? type, string? dataPayload);
}
