using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class VoucherRedemption
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid ExchangeOptionId { get; set; }
    public VoucherExchangeOption ExchangeOption { get; set; } = null!;
    public Guid? UserVoucherId { get; set; }
    public UserVoucher? UserVoucher { get; set; }
    public int PointsUsed { get; set; }
    public VoucherRedemptionStatus Status { get; set; }
    public DateTimeOffset RedeemedAt { get; set; } = DateTimeOffset.UtcNow;
}
