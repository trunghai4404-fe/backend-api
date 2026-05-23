using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class PricingRule : BaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public PricingRuleType RuleType { get; set; }
    public PricingScopeType ScopeType { get; set; }
    public Guid? StationId { get; set; }
    public Station? Station { get; set; }
    public Guid? ChargerId { get; set; }
    public Charger? Charger { get; set; }
    public int Priority { get; set; }
    public decimal? Multiplier { get; set; }
    public decimal? FixedPricePerKwh { get; set; }
    public decimal? MinPricePerKwh { get; set; }
    public decimal? MaxPricePerKwh { get; set; }
    public DateTimeOffset? StartAt { get; set; }
    public DateTimeOffset? EndAt { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? CreatedBy { get; set; }

    public ICollection<PricingTimeWindow> TimeWindows { get; set; } = new List<PricingTimeWindow>();
    public ICollection<PricingOccupancyRule> OccupancyRules { get; set; } = new List<PricingOccupancyRule>();
    public ICollection<PricingHoliday> Holidays { get; set; } = new List<PricingHoliday>();
}
