namespace Backend.Domain.Entities;

public class PricingOccupancyRule
{
    public Guid Id { get; set; }
    public Guid PricingRuleId { get; set; }
    public PricingRule PricingRule { get; set; } = null!;
    public decimal MinOccupancyRate { get; set; }
    public decimal MaxOccupancyRate { get; set; }
    public decimal Multiplier { get; set; } = 1m;
    public string? Label { get; set; }
}
