using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public string Title { get; set; } = default!;
    public string Body { get; set; } = default!;
    public NotificationType Type { get; set; } = NotificationType.SYSTEM;
    public string? Data { get; set; }
    
    public Guid? StationId { get; set; }
    public Station? Station { get; set; }

    public bool IsSent { get; set; } = false;
    public DateTimeOffset? ScheduledAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }

    public bool IsRead { get; set; } = false;
    public DateTimeOffset? ReadAt { get; set; }
}
