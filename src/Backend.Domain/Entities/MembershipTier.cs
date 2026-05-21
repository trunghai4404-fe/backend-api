using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class MembershipTier : BaseEntity
{
    public Guid Id { get; set; }
    public string Code { get; set; } = default!;
    public string Name { get; set; } = default!;
    public int Level { get; set; }
    public int MinLifetimePoints { get; set; }
    public decimal PointMultiplier { get; set; } = 1m;
    public decimal ChargingDiscountPercent { get; set; }
    public decimal BookingDiscountPercent { get; set; }
    public bool PriorityBooking { get; set; }
    public string? BenefitDescription { get; set; }
    public bool IsActive { get; set; } = true;
}
