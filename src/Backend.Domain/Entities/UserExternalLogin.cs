using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class UserExternalLogin : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string Provider { get; set; } = null!;       // e.g., "GOOGLE"
    public string ProviderUserId { get; set; } = null!; // Google Subject ID
    public string Email { get; set; } = null!;
}
