using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class UserLocation : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal? Accuracy { get; set; }
    public string Source { get; set; } = null!;
}
