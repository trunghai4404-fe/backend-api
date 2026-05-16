using Backend.Application.Interfaces;
using FirebaseAdmin.Messaging;

namespace Backend.Infrastructure.Notifications;

public class FirebasePushNotificationService : IPushNotificationService
{
    public FirebasePushNotificationService()
    {
    }

    public async Task SendPushAsync(IEnumerable<string> tokens, string title, string body, string? type, string? dataPayload)
    {
        var tokenList = tokens.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
        if (!tokenList.Any())
        {
            return;
        }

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
            if (FirebaseMessaging.DefaultInstance == null)
            {
                return;
            }

            var response = await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(message);
            if (response == null)
            {
                return;
            }

            if (response.FailureCount > 0)
            {
                // ignore failures silently
            }
        }
        catch
        {
            // ignore exceptions silently
        }
    }
}
