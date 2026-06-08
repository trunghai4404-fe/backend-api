using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Notifications;

public record NotificationDto(
    Guid Id,
    string Title,
    string Body,
    NotificationType Type,
    string? Data,
    bool IsRead,
    DateTimeOffset? ReadAt,
    DateTimeOffset CreatedAt,
    Guid? StationId = null
);

public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);
