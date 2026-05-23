namespace Backend.Domain.Entities;

public class PricingCalculationLog
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid StationId { get; set; }
    public Guid ChargerId { get; set; }
    public Guid? SessionId { get; set; }
    public decimal BasePricePerKwh { get; set; }
    public decimal TimeMultiplier { get; set; } = 1m;
    public decimal OccupancyMultiplier { get; set; } = 1m;
    public decimal HolidayMultiplier { get; set; } = 1m;
    public decimal FinalPricePerKwh { get; set; }
    public decimal OccupancyRate { get; set; }
    public string AppliedRulesJson { get; set; } = "[]";
    public DateTimeOffset CalculatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Station Station { get; set; } = null!;
    public Charger Charger { get; set; } = null!;
    public ChargingSession? Session { get; set; }
}
