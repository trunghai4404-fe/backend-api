using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class User : BaseEntity
{
    public Guid Id { get; set; }
    public string? Phone { get; set; }
    public string? PendingPhone { get; set; }
    public string? Email { get; set; }
    public string? PendingEmail { get; set; }
    public string? FullName { get; set; }
    public string PasswordHash { get; set; } = default!;
    public bool IsVerified { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastLoginAt { get; set; }

    public ICollection<UserRoleMap> Roles { get; set; } = new List<UserRoleMap>();


}
