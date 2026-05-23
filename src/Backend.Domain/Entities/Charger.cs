using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Charger : BaseEntity
{
    public Guid Id { get; set; }
    public Guid StationId { get; set; }
    public string ChargerCode { get; set; } = null!; // unique
    public string? DisplayName { get; set; }
    public ChargerStatus Status { get; set; } = ChargerStatus.AVAILABLE;
    public int MaxPowerW { get; set; }
    public decimal PricePerKwh { get; set; }
    public bool DynamicPricingEnabled { get; set; } = true;
    public DateTime? LastSeenAt { get; set; }
    public Station Station { get; set; } = null!;

}
