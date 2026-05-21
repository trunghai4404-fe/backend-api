using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class UserMembership : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid TierId { get; set; }
    public MembershipTier Tier { get; set; } = null!;
    public int CurrentPoints { get; set; }
    public int LifetimePoints { get; set; }
    public int RedeemedPoints { get; set; }
    public int ExpiredPoints { get; set; }
    public DateTimeOffset? LastEarnedPointsAt { get; set; }
    public DateTimeOffset? TierAchievedAt { get; set; }
}
