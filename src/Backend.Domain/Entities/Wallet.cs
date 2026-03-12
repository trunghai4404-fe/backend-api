using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class Wallet : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public decimal Balance { get; set; } = 0;

    public uint Version { get; set; } // For concurrency in postgres using xmin
}
