namespace Backend.Application.DTOs.Mqtt;

public record HeartbeatMsg(
    DateTimeOffset? Ts,
    int? Rssi,
    string? Status
);

public record TelemetryMsg(
    Guid SessionId,
    DateTimeOffset? Ts,
    decimal EnergyWhTotal,
    decimal? Voltage,
    decimal? Current,
    decimal? PowerW,
    decimal? TemperatureC,
    string? PayloadJson,
    string? State
);

public record AckMsg(
    Guid CommandId,
    bool Success,
    string? Response,
    string? ErrorMessage,
    DateTimeOffset? Ts
);