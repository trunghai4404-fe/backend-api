using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class PointTransaction
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid MembershipId { get; set; }
    public UserMembership Membership { get; set; } = null!;
    public PointTransactionType Type { get; set; }
    public int Points { get; set; }
    public int BalanceAfter { get; set; }
    public PointSourceType SourceType { get; set; }
    public Guid? SourceId { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset? ExpiredAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
