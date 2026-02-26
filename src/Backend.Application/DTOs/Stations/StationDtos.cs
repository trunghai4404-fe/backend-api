using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Stations;

public record StationListItem(
    Guid Id,
    string Name,
    string Address,
    decimal? Lat,
    decimal? Lng,
    StationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record StationDetailResponse(
    Guid Id,
    string Name,
    string Address,
    decimal? Lat,
    decimal? Lng,
    StationStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);

public record CreateStationRequest(
    string Name,
    string Address,
    decimal? Lat,
    decimal? Lng
);

public record UpdateStationRequest(
    string? Name,
    string? Address,
    decimal? Lat,
    decimal? Lng
);

public record UpdateStationStatusRequest(StationStatus Status);

public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);

