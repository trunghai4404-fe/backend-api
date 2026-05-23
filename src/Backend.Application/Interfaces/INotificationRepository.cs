using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface INotificationRepository
{
    Task<(IReadOnlyList<Notification> items, long total)> GetByUserIdAsync(
        Guid userId,
        bool? isRead,
        int page,
        int pageSize,
        CancellationToken ct);

    Task<Notification?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct);
    Task AddAsync(Notification notification, CancellationToken ct);
    Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken ct);
    Task AddBroadcastAsync(string title, string body, Backend.Domain.Enums.NotificationType type, string? data, DateTimeOffset? scheduledAt, bool isSent, CancellationToken ct);
    Task<bool> IsBroadcastReadAsync(Guid notificationId, Guid userId, CancellationToken ct);
    Task MarkBroadcastAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct);
    Task<int> GetTotalUsersCountAsync(CancellationToken ct);
    Task<int> GetReadCountAsync(Guid notificationId, CancellationToken ct);

    /// <summary>
    /// Tạo thông báo cho một nhóm user
    /// </summary>
    Task AddGroupNotificationAsync(
        IEnumerable<Guid> userIds,
        string title,
        string body,
        Backend.Domain.Enums.NotificationType type,
        string? data,
        DateTimeOffset? scheduledAt,
        bool isSent,
        CancellationToken ct);

    Task<(IReadOnlyList<Notification> items, long total)> SearchAsync(Guid? userId, bool? isSent, int page, int pageSize, CancellationToken ct);
    Task<IReadOnlyList<Notification>> GetPendingNotificationsAsync(DateTimeOffset dueAt, int limit, CancellationToken ct);
    Task DeleteAsync(Notification notification, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
