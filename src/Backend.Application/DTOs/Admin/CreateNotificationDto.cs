using System.ComponentModel.DataAnnotations;

namespace Backend.Application.DTOs.Admin;

public class CreateNotificationDto
{
    [Required]
    public string Title { get; set; } = default!;

    [Required]
    public string Body { get; set; } = default!;

    public Backend.Domain.Enums.NotificationType Type { get; set; } = Backend.Domain.Enums.NotificationType.SYSTEM;
    public string? Data { get; set; }
    public DateTimeOffset? ScheduledAt { get; set; }

    /// <summary>
    /// Nếu để trống, thông báo sẽ được gửi cho toàn bộ người dùng (Broadcast).
    /// Nếu có UserId, chỉ gửi cho user đó.
    /// Nếu có UserIds, gửi cho nhóm user chỉ định.
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Danh sách ID của những user cần gửi thông báo.
    /// Nếu có UserIds, UserIds sẽ được ưu tiên so với UserId.
    /// </summary>
    public Guid[]? UserIds { get; set; }
}
