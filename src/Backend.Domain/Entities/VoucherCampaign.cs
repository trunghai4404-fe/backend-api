using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class VoucherCampaign : BaseEntity
{
    public Guid Id { get; set; }
    public Guid VoucherTemplateId { get; set; }
    public VoucherTemplate VoucherTemplate { get; set; } = null!;
    public string Name { get; set; } = default!;
    public VoucherCampaignAudienceType AudienceType { get; set; }
    public string? AudienceConfigJson { get; set; }
    public string SharedVoucherCode { get; set; } = default!;
    public bool UseSharedCode { get; set; }
    public VoucherIssuedFrom IssuedFrom { get; set; }
    public DateTimeOffset? ExpiredAt { get; set; }
    public int TotalTargetUsers { get; set; }
    public int IssuedCount { get; set; }
    public int SkippedCount { get; set; }
    public VoucherCampaignStatus Status { get; set; } = VoucherCampaignStatus.COMPLETED;
    public Guid? CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }
}
