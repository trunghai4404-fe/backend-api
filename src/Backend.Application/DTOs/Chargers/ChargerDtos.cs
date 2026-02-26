using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Chargers;

public record ChargerListItem(
    Guid Id,
    Guid StationId,
    string ChargerCode,
    string? DisplayName,
    ChargerStatus Status,
    int MaxPowerW,
    decimal PricePerKwh,
    DateTimeOffset? LastSeenAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt

);

public record ChargerDetailResponse(
    Guid Id,
    Guid StationId,
    string ChargerCode,
    string? DisplayName,
    ChargerStatus Status,
    int MaxPowerW,
    decimal PricePerKwh,
    DateTimeOffset? LastSeenAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record CreateChargerRequest(
    Guid StationId,
    string ChargerCode,
    string? DisplayName,
    int MaxPowerW,
    decimal PricePerKwh
);

public record UpdateChargerRequest(
    Guid? StationId,
    string? ChargerCode,
    string? DisplayName,
    int? MaxPowerW,
    decimal? PricePerKwh
);

public record UpdateChargerStatusRequest(ChargerStatus Status);

public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);