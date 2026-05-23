using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class ChargingSession : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    public Guid ChargerId { get; set; }
    public Charger Charger { get; set; } = null!;

    public SessionState State { get; set; } = SessionState.CREATED;

    public DateTime? StartAt { get; set; }
    public DateTime? EndAt { get; set; }

    public decimal EnergyKwh { get; set; } = 0m;
    public decimal Cost { get; set; } = 0m;

    //telemetry delta calculation
    public decimal? LastEnergyWhTotal { get; set; }

    public decimal? TargetAmount { get; set; }
    public string Currency { get; set; } = "VND";
    public decimal? AppliedPricePerKwh { get; set; }
    public string? PricingSnapshotJson { get; set; }

    public Invoice? Invoice { get; set; }
}
