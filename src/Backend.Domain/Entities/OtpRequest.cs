namespace Backend.Domain.Entities;

public class OtpRequest
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;

    public string Purpose { get; set; } = default!; //Register or reset_pass
    public string CodeHash { get; set; } = default!;
    public DateTimeOffset ExpiredAt { get; set; }
    public int AttemptCount { get; set; } = 0;
    public DateTimeOffset? VerifiedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}