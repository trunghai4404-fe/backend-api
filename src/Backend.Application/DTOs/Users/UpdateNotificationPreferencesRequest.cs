namespace Backend.Application.DTOs.Users;

public class UpdateNotificationPreferencesRequest
{
    public bool NearbyStationSuggestionEnabled { get; set; }
    public bool PromotionEnabled { get; set; }
    public bool SessionEnabled { get; set; }
    public bool PaymentEnabled { get; set; }
}
