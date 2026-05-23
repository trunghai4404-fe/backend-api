namespace Backend.Domain.Entities;

public class PricingTimeWindow
{
    public Guid Id { get; set; }
    public Guid PricingRuleId { get; set; }
    public PricingRule PricingRule { get; set; } = null!;
    public int? DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public decimal Multiplier { get; set; } = 1m;
    public decimal? FixedPricePerKwh { get; set; }
    public string? Label { get; set; }
}
