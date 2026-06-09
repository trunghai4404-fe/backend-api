using Backend.Application.Interfaces;
using FirebaseAdmin.Messaging;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Notifications;

public class FirebasePushNotificationService : IPushNotificationService
{
    private readonly ILogger<FirebasePushNotificationService> _logger;

    public FirebasePushNotificationService(ILogger<FirebasePushNotificationService> logger)
    {
        _logger = logger;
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
                _logger.LogError("FirebaseApp is not initialized. Push notification was not sent.");
                return;
            }

            var response = await FirebaseMessaging.DefaultInstance.SendEachForMulticastAsync(message);
            if (response.FailureCount > 0)
            {
                var errors = response.Responses
                    .Select((result, index) => new { result, index })
                    .Where(x => !x.result.IsSuccess)
                    .Select(x => $"token[{x.index}]: {x.result.Exception?.Message ?? "Unknown FCM error"}");

                _logger.LogWarning(
                    "FCM multicast completed with {SuccessCount} successes and {FailureCount} failures. Errors: {Errors}",
                    response.SuccessCount,
                    response.FailureCount,
                    string.Join(" | ", errors));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send FCM multicast notification to {TokenCount} device(s).", tokenList.Count);
        }
    }
}
