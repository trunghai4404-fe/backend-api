namespace Backend.Domain.Entities;

public class VoucherExchangeOption
{
    public Guid Id { get; set; }
    public Guid VoucherTemplateId { get; set; }
    public VoucherTemplate VoucherTemplate { get; set; } = null!;
    public string Name { get; set; } = default!;
    public int PointsRequired { get; set; }
    public int? QuantityLimit { get; set; }
    public int RedeemedCount { get; set; }
    public Guid? RequiredTierId { get; set; }
    public MembershipTier? RequiredTier { get; set; }
    public int ValidDays { get; set; } = 30;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? StartAt { get; set; }
    public DateTimeOffset? EndAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
