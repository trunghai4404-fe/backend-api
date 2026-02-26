using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class UserRoleMap
{
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public UserRole Role { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}