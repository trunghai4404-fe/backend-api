using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class UserDevice : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    
    public string FcmToken { get; set; } = default!;
    public string? DeviceName { get; set; }
    public string? DeviceOs { get; set; }
    public DateTimeOffset LastUsedAt { get; set; } = DateTimeOffset.UtcNow;
}
