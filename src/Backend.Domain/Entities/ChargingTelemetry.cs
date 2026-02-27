using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class ChargingTelemetry : BaseEntity
{
    public long Id { get; set; } // bigserial

    public Guid ChargerId { get; set; }
    public Charger Charger { get; set; } = null!;

    public Guid SessionId { get; set; }
    public ChargingSession Session { get; set; } = null!;

    public DateTime Ts { get; set; }

    public decimal? Voltage { get; set; }
    public decimal? Current { get; set; }
    public decimal? PowerW { get; set; }

    // total from device (monotonic)
    public decimal EnergyWhTotal { get; set; }

    public decimal? TemperatureC { get; set; }
    public string? PayloadJson { get; set; }
}