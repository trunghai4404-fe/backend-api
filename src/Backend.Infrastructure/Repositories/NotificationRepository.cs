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
        var query = _dbContext.Notifications.Where(x => x.UserId == userId);
        
        if (isRead.HasValue)
        {
            query = query.Where(x => x.IsRead == isRead.Value);
        }

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt)
                               .Skip((page - 1) * pageSize)
                               .Take(pageSize)
                               .ToListAsync(ct);

        return (items, total);
    }

    public Task<Notification?> FindByIdAsync(Guid id, CancellationToken ct)
    {
        return _dbContext.Notifications.FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct)
    {
        return _dbContext.Notifications.CountAsync(x => x.UserId == userId && !x.IsRead, ct);
    }

    public async Task AddAsync(Notification notification, CancellationToken ct)
    {
        await _dbContext.Notifications.AddAsync(notification, ct);
    }

    public async Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken ct)
    {
        await _dbContext.Notifications.AddRangeAsync(notifications, ct);
    }

    public async Task AddBroadcastAsync(string title, string body, Backend.Domain.Enums.NotificationType type, string? data, CancellationToken ct)
    {
        var userIds = await _dbContext.Users.Select(x => x.Id).ToListAsync(ct);
        var notifications = userIds.Select(uid => new Notification
        {
            Id = Guid.NewGuid(),
            UserId = uid,
            Title = title,
            Body = body,
            Type = type,
            Data = data
        });
        await _dbContext.Notifications.AddRangeAsync(notifications, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _dbContext.SaveChangesAsync(ct);
    }
}
