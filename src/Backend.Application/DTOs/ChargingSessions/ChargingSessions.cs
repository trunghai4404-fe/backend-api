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
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    Guid? InvoiceId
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
