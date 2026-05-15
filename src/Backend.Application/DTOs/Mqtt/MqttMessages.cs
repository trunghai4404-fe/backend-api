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

public record QrTokenRequestMsg(
    string? RequestId,
    DateTimeOffset? Ts
);

public record QrTokenResponseMsg(
    string Status,
    string? Message,
    string? RequestId,
    string ChargerCode,
    string? QrCodeData,
    DateTimeOffset ServerTime,
    DateTimeOffset? ExpiresAt,
    int? TtlSeconds
);
