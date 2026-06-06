using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Wallets;

public record WalletResponse(
    Guid Id,
    Guid UserId,
    decimal Balance,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record WalletTransactionResponse(
    Guid Id,
    Guid WalletId,
    decimal Amount,
    WalletTxType TxType,
    string? ReferenceId,
    string? Description,
    DateTimeOffset CreatedAt
);

/// <summary>
/// Thông tin giao dịch phong phú dùng cho màn hình lịch sử giao dịch.
/// Với giao dịch loại PAYMENT sẽ có thêm thông tin tên trạm sạc, điện tiêu thụ, v.v.
/// </summary>
public record RichTransactionResponse(
    Guid Id,
    Guid WalletId,
    decimal Amount,
    WalletTxType TxType,
    string? ReferenceId,
    string? Description,
    DateTimeOffset CreatedAt,

    // Thông tin phiên sạc (chỉ có khi TxType = PAYMENT)
    Guid? SessionId,
    Guid? InvoiceId,
    string? StationName,
    string? StationAddress,
    string? ChargerName,
    decimal? EnergyKwh,          // Tổng số điện tiêu thụ (kWh)
    DateTime? ChargingStartAt,
    DateTime? ChargingEndAt,
    PaymentStatus? PaymentStatus  // Trạng thái thanh toán hóa đơn
);

public record WalletTransactionSummaryResponse(
    Guid Id,
    Guid WalletId,
    decimal Amount,
    WalletTxType TxType,
    string? ReferenceId,
    string? Description,
    DateTimeOffset CreatedAt,
    Guid? SessionId,
    Guid? InvoiceId,
    PaymentStatus? PaymentStatus
);

public record WalletTransactionDetailResponse(
    Guid Id,
    Guid WalletId,
    decimal Amount,
    WalletTxType TxType,
    string? ReferenceId,
    string? Description,
    DateTimeOffset CreatedAt,
    PaymentStatus? PaymentStatus,
    Guid? InvoiceId,
    TransactionSessionDetails? Session
);

public record TransactionSessionDetails(
    Guid SessionId,
    string? StationName,
    string? StationAddress,
    string? ChargerName,
    decimal? EnergyKwh,
    DateTime? ChargingStartAt,
    DateTime? ChargingEndAt
);

public record TopupRequest(
    decimal Amount,
    string? Description
);

public record WithdrawRequest(
    decimal Amount,
    string? Description
);

public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);
