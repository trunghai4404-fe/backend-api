using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Bookings;

// ========================
// REQUEST DTOs
// ========================

/// <summary>Yêu cầu đặt chỗ trước</summary>
public record CreateBookingRequest(
    Guid ChargerId,
    double UserLat,
    double UserLng
);

/// <summary>Yêu cầu quét QR để xác thực vào màn hình sạc</summary>
public record QrScanRequest(
    string ChargerId,   // ChargerCode e.g. "CHG_001"
    double UserLat,
    double UserLng,
    string QrCodeData   // Chuỗi bóc từ QR: "CHG_001|<timestamp_unix>|<hmac>"
);

// ========================
// RESPONSE DTOs
// ========================

public record BookingResponse(
    Guid Id,
    string BookingCode,
    Guid ChargerId,
    string ChargerCode,
    string? ChargerDisplayName,
    BookingStatus Status,
    DateTime StartTime,
    DateTime ExpiryTime,
    decimal BookingFee,
    double DistanceKm,
    DateTimeOffset CreatedAt
);

public record QrScanResponse(
    string Status,          // "SUCCESS" | "ERROR"
    string Message,
    QrScanData? Data
);

public record QrScanData(
    bool IsReserved,        // true = có booking, false = khách vãng lai
    string? BookingId,
    QrScanConfig Config
);

public record QrScanConfig(
    decimal PricePerKwh,
    int MaxPower,
    decimal? SuggestedTarget
);
