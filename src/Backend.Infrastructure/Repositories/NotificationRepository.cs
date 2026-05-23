using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _dbContext;

    public NotificationRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(IReadOnlyList<Notification> items, long total)> GetByUserIdAsync(
        Guid userId,
        bool? isRead,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var userRegisteredAt = await _dbContext.Users
            .Where(x => x.Id == userId)
            .Select(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);

        var query = _dbContext.Notifications.Where(x => x.IsSent &&
            (x.UserId == userId || (x.UserId == Guid.Empty && x.CreatedAt >= userRegisteredAt)));

        if (isRead.HasValue)
        {
            if (isRead.Value)
            {
                query = query.Where(x =>
                    (x.UserId == userId && x.IsRead) ||
                    (x.UserId == Guid.Empty && _dbContext.NotificationReadStatuses.Any(r => r.NotificationId == x.Id && r.UserId == userId))
                );
            }
            else
            {
                query = query.Where(x =>
                    (x.UserId == userId && !x.IsRead) ||
                    (x.UserId == Guid.Empty && !_dbContext.NotificationReadStatuses.Any(r => r.NotificationId == x.Id && r.UserId == userId))
                );
            }
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt)
                               .Skip((page - 1) * pageSize)
                               .Take(pageSize)
                               .ToListAsync(ct);

        // Populate in-memory IsRead and ReadAt for broadcasts
        var broadcastIds = items.Where(x => x.UserId == Guid.Empty).Select(x => x.Id).ToList();
        if (broadcastIds.Any())
        {
            var readStatuses = await _dbContext.NotificationReadStatuses
                .Where(x => x.UserId == userId && broadcastIds.Contains(x.NotificationId))
                .ToDictionaryAsync(x => x.NotificationId, x => x.ReadAt, ct);

            foreach (var item in items)
            {
                if (item.UserId == Guid.Empty)
                {
                    if (readStatuses.TryGetValue(item.Id, out var readAt))
                    {
                        item.IsRead = true;
                        item.ReadAt = readAt;
                    }
                    else
                    {
                        item.IsRead = false;
                        item.ReadAt = null;
                    }
                }
            }
        }

        return (items, total);
    }

    public Task<Notification?> FindByIdAsync(Guid id, CancellationToken ct)
    {
        return _dbContext.Notifications.FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct)
    {
        var userRegisteredAt = await _dbContext.Users
            .Where(x => x.Id == userId)
            .Select(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);

        var personalUnread = await _dbContext.Notifications
            .CountAsync(x => x.UserId == userId && x.IsSent && !x.IsRead, ct);

        var broadcastUnread = await _dbContext.Notifications
            .CountAsync(x => x.UserId == Guid.Empty && x.IsSent 
                && x.CreatedAt >= userRegisteredAt
                && !_dbContext.NotificationReadStatuses.Any(r => r.NotificationId == x.Id && r.UserId == userId), ct);

        return personalUnread + broadcastUnread;
    }

    public async Task AddAsync(Notification notification, CancellationToken ct)
    {
        await _dbContext.Notifications.AddAsync(notification, ct);
    }

    public async Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken ct)
    {
        await _dbContext.Notifications.AddRangeAsync(notifications, ct);
    }

    public async Task AddBroadcastAsync(string title, string body, Backend.Domain.Enums.NotificationType type, string? data, DateTimeOffset? scheduledAt, bool isSent, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = Guid.Empty, // Guid.Empty indicates broadcast
            Title = title,
            Body = body,
            Type = type,
            Data = data,
            ScheduledAt = scheduledAt,
            IsSent = isSent,
            SentAt = isSent ? now : null
        };
        await _dbContext.Notifications.AddAsync(notification, ct);
    }

    public async Task<bool> IsBroadcastReadAsync(Guid notificationId, Guid userId, CancellationToken ct)
    {
        return await _dbContext.NotificationReadStatuses
            .AnyAsync(x => x.NotificationId == notificationId && x.UserId == userId, ct);
    }

    public async Task MarkBroadcastAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct)
    {
        var status = new NotificationReadStatus
        {
            Id = Guid.NewGuid(),
            NotificationId = notificationId,
            UserId = userId,
            ReadAt = DateTimeOffset.UtcNow
        };
        await _dbContext.NotificationReadStatuses.AddAsync(status, ct);
    }

    public Task<int> GetTotalUsersCountAsync(CancellationToken ct)
    {
        return _dbContext.Users.CountAsync(ct);
    }

    public Task<int> GetReadCountAsync(Guid notificationId, CancellationToken ct)
    {
        return _dbContext.NotificationReadStatuses.CountAsync(x => x.NotificationId == notificationId, ct);
    }

    public async Task AddGroupNotificationAsync(
        IEnumerable<Guid> userIds,
        string title,
        string body,
        Backend.Domain.Enums.NotificationType type,
        string? data,
        DateTimeOffset? scheduledAt,
        bool isSent,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var userIdList = userIds.Distinct().ToList();
        var notifications = userIdList.Select(uid => new Notification
        {
            Id = Guid.NewGuid(),
            UserId = uid,
            Title = title,
            Body = body,
            Type = type,
            Data = data,
            ScheduledAt = scheduledAt,
            IsSent = isSent,
            SentAt = isSent ? now : null
        });
        await _dbContext.Notifications.AddRangeAsync(notifications, ct);
    }

    public async Task<(IReadOnlyList<Notification> items, long total)> SearchAsync(Guid? userId, bool? isSent, int page, int pageSize, CancellationToken ct)
    {
        var query = _dbContext.Notifications.AsQueryable();

        if (userId.HasValue)
        {
            query = query.Where(x => x.UserId == userId.Value);
        }

        if (isSent.HasValue)
        {
            query = query.Where(x => x.IsSent == isSent.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt)
                               .Skip((page - 1) * pageSize)
                               .Take(pageSize)
                               .ToListAsync(ct);

        return (items, total);
    }

    public async Task<IReadOnlyList<Notification>> GetPendingNotificationsAsync(DateTimeOffset dueAt, int limit, CancellationToken ct)
    {
        var notifications = await _dbContext.Notifications
            .Where(x => !x.IsSent && x.ScheduledAt.HasValue && x.ScheduledAt <= dueAt)
            .OrderBy(x => x.ScheduledAt)
            .Take(limit)
            .ToListAsync(ct);

        return notifications;
    }

    public Task DeleteAsync(Notification notification, CancellationToken ct)
    {
        _dbContext.Notifications.Remove(notification);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _dbContext.SaveChangesAsync(ct);
    }
}
