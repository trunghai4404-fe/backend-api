using Backend.Domain.Enums;

namespace Backend.Application.DTOs.ChargingSessions;

public record CreateSessionRequest(Guid ChargerId, decimal? TargetAmount);

public record SessionListItem(
    Guid Id,
    Guid ChargerId,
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