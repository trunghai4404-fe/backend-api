using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class UserVoucher
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid VoucherTemplateId { get; set; }
    public VoucherTemplate VoucherTemplate { get; set; } = null!;
    public Guid? CampaignId { get; set; }
    public VoucherCampaign? Campaign { get; set; }
    public string VoucherCode { get; set; } = default!;
    public UserVoucherStatus Status { get; set; } = UserVoucherStatus.AVAILABLE;
    public VoucherIssuedFrom IssuedFrom { get; set; }
    public DateTimeOffset? ExpiredAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
    public Guid? InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
