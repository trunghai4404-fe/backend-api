using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Admin;

public record AdminNotificationDto(
    Guid Id,
    Guid UserId,
    string Title,
    string Body,
    NotificationType Type,
    string? Data,
    bool IsSent,
    DateTimeOffset? SentAt,
    DateTimeOffset? ScheduledAt,
    bool IsRead,
    DateTimeOffset? ReadAt,
    DateTimeOffset CreatedAt
);
