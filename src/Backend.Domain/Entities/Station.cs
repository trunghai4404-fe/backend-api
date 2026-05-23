using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Station : BaseEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = default!;
    public string Address { get; set; } = default!;
    public decimal? Lat { get; set; }
    public decimal? Lng { get; set; }
    public StationStatus Status { get; set; } = StationStatus.ACTIVE;
    public bool DynamicPricingEnabled { get; set; } = true;

    public ICollection<Charger> Chargers { get; set; } = new List<Charger>();
}
