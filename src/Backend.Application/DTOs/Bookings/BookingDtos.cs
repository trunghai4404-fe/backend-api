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
    double UserLat,
    double UserLng,
    string QrCodeData   // Chuỗi QR do backend phát: "Q1|CHG_001|<exp36>|<nonce>|<sig>"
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
    Guid ChargerId,
    string ChargerCode,
    QrScanConfig Config
);

public record QrScanConfig(
    decimal PricePerKwh,
    int MaxPower,
    decimal? SuggestedTarget
);
