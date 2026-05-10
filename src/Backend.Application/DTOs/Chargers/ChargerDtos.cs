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

// ---- Monitoring ----

public record ChargerMonitoringItem(
    Guid Id,
    Guid StationId,
    string StationName,
    string ChargerCode,
    string? DisplayName,
    ChargerStatus Status,
    int MaxPowerW,
    decimal PricePerKwh,
    DateTimeOffset? LastSeenAt,
    bool IsOnline,
    ActiveSessionInfo? ActiveSession,
    LatestTelemetryInfo? LatestTelemetry
);

public record ActiveSessionInfo(
    Guid SessionId,
    Guid UserId,
    SessionState State,
    DateTimeOffset? StartAt,
    decimal EnergyKwh,
    decimal Cost
);

public record LatestTelemetryInfo(
    DateTimeOffset Ts,
    decimal? Voltage,
    decimal? Current,
    decimal? PowerW,
    decimal? TemperatureC
);

//Heartbeat
public record ChargerHeartbeatDto(
    long Id,
    DateTimeOffset Ts,
    string? FirmwareVersion,
    string? IpAddress
);
public record ChargerHeartbeatListResponse(
    IReadOnlyList<ChargerHeartbeatDto> Items,
    long Total,
    int Page,
    int PageSize
);

public record ChargerStatusSummaryItem(
    ChargerStatus Status,
    long Count
);

public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);