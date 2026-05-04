using Backend.Application.Interfaces;
using FirebaseAdmin.Messaging;

namespace Backend.Infrastructure.Notifications;

public class FirebasePushNotificationService : IPushNotificationService
{
    public async Task SendPushAsync(IEnumerable<string> tokens, string title, string body, string? type, string? dataPayload)
    {
        var tokenList = tokens.ToList();
        if (!tokenList.Any()) return;

        var dataDict = new Dictionary<string, string>();
        if (!string.IsNullOrEmpty(type))
        {
            dataDict.Add("type", type);
        }
        if (!string.IsNullOrEmpty(dataPayload))
        {
            dataDict.Add("payload", dataPayload);
        }

        var message = new MulticastMessage
        {
            Tokens = tokenList,
            Notification = new Notification
            {
                Title = title,
                Body = body
            },
            Data = dataDict
        };

        try
        {
            // Send to multiple devices
            var response = await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(message);
            // We could log failures here: response.Responses.Where(r => !r.IsSuccess)...
        }
        catch (Exception ex)
        {
            // Handle or log error
            Console.WriteLine($"Firebase push failed: {ex.Message}");
        }
    }
}
