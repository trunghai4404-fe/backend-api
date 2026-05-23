using Backend.Domain.Enums;

namespace Backend.Application.DTOs.ChargingSessions;

public record CreateSessionRequest(Guid ChargerId, decimal? TargetAmount, string? QrCodeData = null);

public record SessionListItem(
    Guid Id,
    Guid ChargerId,
    string displayName,
    SessionState State,
    DateTime? StartAt,
    DateTime? EndAt,
    decimal EnergyKwh,
    decimal Cost,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
public record SessionDetailResponse(
    Guid Id,
    Guid UserId,
    Guid ChargerId,
    string displayName,
    SessionState State,
    DateTime? StartAt,
    DateTime? EndAt,
    decimal EnergyKwh,
    decimal Cost,
    decimal? TargetAmount,
    string Currency,
    decimal? AppliedPricePerKwh,
    string? PricingSnapshotJson,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    Guid? InvoiceId
);

public record ChargingSessionDetailResponse(
    Guid Id,
    SessionState State,
    DateTime? StartAt,
    DateTime? EndAt,
    TimeSpan? Duration,
    decimal EnergyKwh,
    decimal Cost,
    decimal? TargetAmount,
    string Currency,
    decimal? AppliedPricePerKwh,
    string? PricingSnapshotJson,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    SessionUserDetail User,
    SessionChargerDetail Charger,
    SessionInvoiceDetail? Invoice,
    SessionPaymentDetail? Payment,
    SessionBookingDetail? Booking
);

public record SessionUserDetail(
    Guid UserId,
    string? FullName,
    string? Email,
    string? Phone,
    bool IsVerified,
    bool IsActive,
    DateTimeOffset? LastLoginAt,
    Guid? VehicleModelId,
    string[] Roles
);

public record SessionChargerDetail(
    Guid ChargerId,
    Guid StationId,
    string ChargerCode,
    string? DisplayName,
    ChargerStatus Status,
    int MaxPowerW,
    decimal PricePerKwh,
    DateTime? LastSeenAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    SessionStationDetail? Station
);

public record SessionStationDetail(
    Guid StationId,
    string StationName,
    string StationAddress,
    decimal? Lat,
    decimal? Lng,
    StationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record SessionInvoiceDetail(
    Guid InvoiceId,
    decimal Amount,
    string Currency,
    InvoiceStatus Status,
    DateTime? PaidAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record SessionPaymentDetail(
    Guid? TransactionId,
    string PaymentMethod,
    PaymentStatus PaymentStatus,
    PaymentType? PaymentType,
    decimal Amount,
    string Currency,
    string? ProviderTransactionId,
    string? ReferenceId,
    DateTimeOffset? TransactionDate,
    DateTimeOffset? TransactionUpdatedAt,
    string Description
);

public record SessionBookingDetail(
    Guid BookingId,
    string BookingCode,
    BookingStatus Status,
    DateTime StartTime,
    DateTime ExpiryTime,
    decimal BookingFee,
    double DistanceKm,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);

public record SessionListWithTotalsResponse(
    int Page,
    int PageSize,
    long Total,
    decimal TotalEnergyKwh,
    decimal TotalPaidAmount,
    IReadOnlyList<SessionListItem> Items
);

public record SessionStateSummary(
    int Created,
    int Running,
    int Paused,
    int Stopped,
    int Billed,
    int Complete,
    int Failed,
    int Cancelled
);

public record SessionPricingResponse(
    Guid SessionId,
    decimal? AppliedPricePerKwh,
    string? PricingSnapshotJson
);
