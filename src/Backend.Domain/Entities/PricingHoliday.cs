namespace Backend.Domain.Entities;

public class PricingHoliday
{
    public Guid Id { get; set; }
    public Guid PricingRuleId { get; set; }
    public PricingRule PricingRule { get; set; } = null!;
    public string Name { get; set; } = null!;
    public DateOnly HolidayDate { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public decimal Multiplier { get; set; } = 1m;
    public decimal? FixedPricePerKwh { get; set; }
}
