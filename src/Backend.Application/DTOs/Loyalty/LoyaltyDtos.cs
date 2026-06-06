using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Loyalty;

public record LoyaltyPagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);

public record MembershipTierDto(
    Guid Id,
    string Code,
    string Name,
    int Level,
    int MinLifetimePoints,
    decimal PointMultiplier,
    decimal ChargingDiscountPercent,
    decimal BookingDiscountPercent,
    bool PriorityBooking,
    string? BenefitDescription,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record UpsertMembershipTierRequest(
    string Code,
    string Name,
    int Level,
    int MinLifetimePoints,
    decimal PointMultiplier,
    decimal ChargingDiscountPercent,
    decimal BookingDiscountPercent,
    bool PriorityBooking,
    string? BenefitDescription,
    bool IsActive
);

public record UserMembershipDto(
    Guid Id,
    Guid UserId,
    MembershipTierDto Tier,
    int CurrentPoints,
    int LifetimePoints,
    int RedeemedPoints,
    int ExpiredPoints,
    DateTimeOffset? LastEarnedPointsAt,
    DateTimeOffset? TierAchievedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    string? NextTierName = null,
    int? NextTierMinPoints = null,
    int? PointsToNextTier = null
);

public record UpsertUserMembershipRequest(
    Guid UserId,
    Guid TierId,
    int CurrentPoints,
    int LifetimePoints,
    int RedeemedPoints,
    int ExpiredPoints
);

public record AdjustPointsRequest(
    Guid UserId,
    int Points,
    string? Description
);

public record PointTransactionDto(
    Guid Id,
    Guid UserId,
    Guid MembershipId,
    PointTransactionType Type,
    int Points,
    int BalanceAfter,
    PointSourceType SourceType,
    Guid? SourceId,
    string? Description,
    DateTimeOffset? ExpiredAt,
    DateTimeOffset CreatedAt
);

public record VoucherTemplateDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    VoucherDiscountType DiscountType,
    decimal DiscountValue,
    decimal? MaxDiscountAmount,
    decimal? MinInvoiceAmount,
    VoucherApplicableType ApplicableType,
    int? UsageLimit,
    int UsedCount,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record UpsertVoucherTemplateRequest(
    string Code,
    string Name,
    string? Description,
    VoucherDiscountType DiscountType,
    decimal DiscountValue,
    decimal? MaxDiscountAmount,
    decimal? MinInvoiceAmount,
    VoucherApplicableType ApplicableType,
    int? UsageLimit,
    bool IsActive
);

public record UserVoucherDto(
    Guid Id,
    Guid UserId,
    Guid VoucherTemplateId,
    Guid? CampaignId,
    string TemplateCode,
    string TemplateName,
    string VoucherCode,
    UserVoucherStatus Status,
    VoucherIssuedFrom IssuedFrom,
    VoucherDiscountType DiscountType,
    decimal DiscountValue,
    decimal? MaxDiscountAmount,
    decimal? MinInvoiceAmount,
    VoucherApplicableType ApplicableType,
    DateTimeOffset? ExpiredAt,
    DateTimeOffset? UsedAt,
    Guid? InvoiceId,
    DateTimeOffset CreatedAt
);

public record AdminIssueUserVoucherRequest(
    Guid VoucherTemplateId,
    VoucherCampaignAudienceType? AudienceType,
    Guid? UserId,
    Guid[]? UserIds,
    string[]? TierCodes,
    int? MinTierLevel,
    string? CampaignName,
    string? VoucherCode,
    VoucherIssuedFrom IssuedFrom,
    DateTimeOffset? ExpiredAt,
    int? ValidDays,
    bool? UseSharedCode
);

public record AdminUpsertUserVoucherRequest(
    Guid UserId,
    Guid VoucherTemplateId,
    string? VoucherCode,
    UserVoucherStatus Status,
    VoucherIssuedFrom IssuedFrom,
    DateTimeOffset? ExpiredAt,
    Guid? InvoiceId
);

public record VoucherCampaignDto(
    Guid Id,
    Guid VoucherTemplateId,
    string VoucherTemplateCode,
    string VoucherTemplateName,
    string Name,
    VoucherCampaignAudienceType AudienceType,
    string? AudienceConfigJson,
    string SharedVoucherCode,
    bool UseSharedCode,
    VoucherIssuedFrom IssuedFrom,
    DateTimeOffset? ExpiredAt,
    int TotalTargetUsers,
    int IssuedCount,
    int SkippedCount,
    VoucherCampaignStatus Status,
    Guid? CreatedByUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record VoucherCampaignIssueResult(
    VoucherCampaignDto Campaign,
    int TotalTargetUsers,
    int IssuedCount,
    int SkippedCount,
    string SharedVoucherCode,
    IReadOnlyList<UserVoucherDto> IssuedVouchers
);

public record VoucherExchangeOptionDto(
    Guid Id,
    Guid VoucherTemplateId,
    string VoucherTemplateCode,
    string VoucherTemplateName,
    string Name,
    int PointsRequired,
    int? QuantityLimit,
    int RedeemedCount,
    Guid? RequiredTierId,
    string? RequiredTierCode,
    int ValidDays,
    bool IsActive,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt,
    DateTimeOffset CreatedAt
);

public record UpsertVoucherExchangeOptionRequest(
    Guid VoucherTemplateId,
    string Name,
    int PointsRequired,
    int? QuantityLimit,
    Guid? RequiredTierId,
    int ValidDays,
    bool IsActive,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt
);

public record RedeemVoucherRequest(Guid ExchangeOptionId);

public record VoucherRedemptionDto(
    Guid Id,
    Guid UserId,
    Guid ExchangeOptionId,
    Guid? UserVoucherId,
    int PointsUsed,
    VoucherRedemptionStatus Status,
    DateTimeOffset RedeemedAt
);

public record ApplyVoucherRequest(
    Guid? UserVoucherId,
    string? VoucherCode
);

public record VoucherPreviewResponse(
    Guid InvoiceId,
    Guid UserVoucherId,
    string VoucherCode,
    decimal OriginalAmount,
    decimal DiscountAmount,
    decimal FinalAmount,
    string Currency
);
