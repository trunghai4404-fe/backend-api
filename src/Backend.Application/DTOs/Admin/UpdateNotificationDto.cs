using System.ComponentModel.DataAnnotations;

namespace Backend.Application.DTOs.Admin;

public class UpdateNotificationDto
{
    [Required]
    public string Title { get; set; } = default!;

    [Required]
    public string Body { get; set; } = default!;

    public Backend.Domain.Enums.NotificationType Type { get; set; } = Backend.Domain.Enums.NotificationType.SYSTEM;
    public string? Data { get; set; }
    public DateTimeOffset? ScheduledAt { get; set; }
}
