using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Invoice;

/// <summary>Thong tin chi tiet hoa don dien tu voi day du du lieu lien quan.</summary>
public record InvoiceDetailResponse(
    Guid InvoiceId,
    string InvoiceNumber,
    decimal OriginalAmount,
    decimal DiscountAmount,
    decimal TotalAmount,
    string Currency,
    InvoiceStatus InvoiceStatus,
    DateTime? PaidAt,
    DateTimeOffset InvoiceCreatedAt,
    DateTimeOffset? InvoiceUpdatedAt,
    UserDetailForInvoice User,
    ChargingSessionDetail ChargingSession,
    PaymentDetail? Payment,
    BookingDetailForInvoice? Booking,
    decimal BookingFee,
    string? BookingCode,
    double? BookingDistanceKm
);

/// <summary>Thong tin nguoi dung tren hoa don.</summary>
public record UserDetailForInvoice(
    Guid UserId,
    string? FullName,
    string? Email,
    string? Phone,
    bool IsVerified,
    bool IsActive,
    DateTimeOffset? LastLoginAt,
    Guid? VehicleModelId
);

/// <summary>Chi tiet phien sac.</summary>
public record ChargingSessionDetail(
    Guid SessionId,
    Guid UserId,
    SessionState State,
    DateTime? StartAt,
    DateTime? EndAt,
    decimal EnergyKwh,
    decimal SessionCost,
    string Currency,
    decimal? TargetAmount,
    TimeSpan? Duration,
    DateTimeOffset SessionCreatedAt,
    DateTimeOffset? SessionUpdatedAt,
    Guid ChargerId,
    string ChargerCode,
    string? ChargerDisplayName,
    ChargerStatus ChargerStatus,
    int ChargerMaxPowerW,
    decimal ChargerPricePerKwh,
    DateTime? ChargerLastSeenAt,
    StationDetailForInvoice Station
);

/// <summary>Chi tiet tram sac.</summary>
public record StationDetailForInvoice(
    Guid StationId,
    string StationName,
    string StationAddress,
    decimal? Lat,
    decimal? Lng,
    StationStatus StationStatus,
    DateTimeOffset StationCreatedAt,
    DateTimeOffset? StationUpdatedAt
);

/// <summary>Chi tiet booking duoc khau tru vao hoa don, neu co.</summary>
public record BookingDetailForInvoice(
    Guid BookingId,
    string BookingCode,
    BookingStatus BookingStatus,
    DateTime StartTime,
    DateTime ExpiryTime,
    decimal BookingFee,
    double DistanceKm,
    DateTimeOffset BookingCreatedAt,
    DateTimeOffset? BookingUpdatedAt
);

/// <summary>Chi tiet phuong thuc thanh toan.</summary>
public record PaymentDetail(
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
