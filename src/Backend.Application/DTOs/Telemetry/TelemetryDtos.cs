namespace Backend.Application.DTOs.Telemetry;

public record TelemetryIngestRequest(
    Guid SessionId,
    DateTime Ts,
    decimal EnergyWhTotal,
    decimal? Voltage,
    decimal? Current,
    decimal? PowerW,
    decimal? TemperatureC,
    string? PayloadJson
);