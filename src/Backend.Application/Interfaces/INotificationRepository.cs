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
    Task AddBroadcastAsync(string title, string body, Backend.Domain.Enums.NotificationType type, string? data, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
