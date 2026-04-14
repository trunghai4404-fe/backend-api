using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Stations;

public record StationListItem(
    Guid Id,
    string Name,
    string Address,
    decimal? Lat,
    decimal? Lng,
    StationStatus Status,
    int TotalChargers,
    int AvailableChargers,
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
    int TotalChargers,
    int AvailableChargers,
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

// ---- Nearby ----

/// <summary>
/// Kết quả trả về cho endpoint GET /stations/nearby.
/// DistanceKm là khoảng cách tính theo đường chim bay (Haversine).
/// </summary>
public record NearbyStationItem(
    Guid Id,
    string Name,
    string Address,
    decimal Lat,
    decimal Lng,
    StationStatus Status,
    int TotalChargers,
    int AvailableChargers,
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

