using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class NotificationReadStatus : BaseEntity
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public Notification? Notification { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public DateTimeOffset ReadAt { get; set; }
}
