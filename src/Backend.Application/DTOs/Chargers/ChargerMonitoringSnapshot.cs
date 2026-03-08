using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Chargers;

/// <summary>
/// Dữ liệu thô từ repository cho màn hình giám sát charger.
/// Bao gồm charger cơ bản + active session (nếu có) + telemetry mới nhất (nếu có).
/// </summary>
public class ChargerMonitoringSnapshot
{
    // Charger
    public Guid Id { get; init; }
    public Guid StationId { get; init; }
    public string StationName { get; init; } = null!;
    public string ChargerCode { get; init; } = null!;
    public string? DisplayName { get; init; }
    public ChargerStatus Status { get; init; }
    public int MaxPowerW { get; init; }
    public decimal PricePerKwh { get; init; }
    public DateTimeOffset? LastSeenAt { get; init; }

    // Active session (nullable)
    public Guid? SessionId { get; init; }
    public Guid? SessionUserId { get; init; }
    public SessionState? SessionState { get; init; }
    public DateTimeOffset? SessionStartAt { get; init; }
    public decimal? SessionEnergyKwh { get; init; }
    public decimal? SessionCost { get; init; }

    // Latest telemetry (nullable)
    public DateTimeOffset? TelemetryTs { get; init; }
    public decimal? TelemetryVoltage { get; init; }
    public decimal? TelemetryCurrent { get; init; }
    public decimal? TelemetryPowerW { get; init; }
    public decimal? TelemetryTemperatureC { get; init; }
}
