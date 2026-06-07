using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class UserNotificationPreference : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public bool NearbyStationSuggestionEnabled { get; set; } = true;
    public bool PromotionEnabled { get; set; } = true;
    public bool SessionEnabled { get; set; } = true;
    public bool PaymentEnabled { get; set; } = true;
}
