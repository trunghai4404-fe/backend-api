using Backend.Application.DTOs.Admin;
using Backend.Application.DTOs.Users;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using NotificationDtos = Backend.Application.DTOs.Notifications;

namespace Backend.Application.Services;

public class NotificationService
{
    private readonly INotificationRepository _notifications;
    private readonly IUserDeviceRepository _userDevices;
    private readonly IPushNotificationService _pushService;

    public NotificationService(
        INotificationRepository notifications,
        IUserDeviceRepository userDevices,
        IPushNotificationService pushService)
    {
        _notifications = notifications;
        _userDevices = userDevices;
        _pushService = pushService;
    }

    public async Task BindDeviceAsync(Guid userId, BindDeviceDto req, CancellationToken ct)
    {
        var existing = await _userDevices.FindByTokenAsync(req.FcmToken, ct);
        if (existing != null)
        {
            if (existing.UserId != userId)
            {
                // Unbind from other user and bind to current
                existing.UserId = userId;
                existing.DeviceName = req.DeviceName;
                existing.DeviceOs = req.DeviceOs;
                existing.LastUsedAt = DateTimeOffset.UtcNow;
            }
            else
            {
                existing.LastUsedAt = DateTimeOffset.UtcNow;
            }
        }
        else
        {
            var device = new UserDevice
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                FcmToken = req.FcmToken,
                DeviceName = req.DeviceName,
                DeviceOs = req.DeviceOs,
                LastUsedAt = DateTimeOffset.UtcNow
            };
            await _userDevices.AddAsync(device, ct);
        }

        await _userDevices.SaveChangesAsync(ct);
    }

    public async Task UnbindDeviceAsync(string fcmToken, CancellationToken ct)
    {
        var existing = await _userDevices.FindByTokenAsync(fcmToken, ct);
        if (existing != null)
        {
            await _userDevices.DeleteAsync(existing, ct);
            await _userDevices.SaveChangesAsync(ct);
        }
    }

    public async Task<NotificationDtos.PagedResult<NotificationDtos.NotificationDto>> GetMyNotificationsAsync(
        Guid userId, bool? isRead, int page, int pageSize, CancellationToken ct)
    {
        var (items, total) = await _notifications.GetByUserIdAsync(userId, isRead, page, pageSize, ct);
        var dtos = items.Select(x => new NotificationDtos.NotificationDto(
            x.Id,
            x.Title,
            x.Body,
            x.Type,
            x.Data,
            x.IsRead,
            x.ReadAt,
            x.CreatedAt,
            x.StationId
        )).ToList();

        return new NotificationDtos.PagedResult<NotificationDtos.NotificationDto>(page, pageSize, total, dtos);
    }

    public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct)
    {
        return _notifications.GetUnreadCountAsync(userId, ct);
    }

    public async Task<IReadOnlyList<Backend.Application.DTOs.Users.UserDeviceDto>> GetMyDevicesAsync(Guid userId, CancellationToken ct)
    {
        var devices = await _userDevices.GetByUserIdAsync(userId, ct);
        return devices.Select(x => new Backend.Application.DTOs.Users.UserDeviceDto(
            x.FcmToken,
            x.DeviceName,
            x.DeviceOs,
            x.LastUsedAt
        )).ToList();
    }

    public async Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken ct)
    {
        var notif = await _notifications.FindByIdAsync(notificationId, ct);
        if (notif == null) return;

        if (notif.UserId == userId)
        {
            if (!notif.IsRead)
            {
                notif.IsRead = true;
                notif.ReadAt = DateTimeOffset.UtcNow;
                await _notifications.SaveChangesAsync(ct);
            }
        }
        else if (notif.UserId == null)
        {
            var alreadyRead = await _notifications.IsBroadcastReadAsync(notificationId, userId, ct);
            if (!alreadyRead)
            {
                await _notifications.MarkBroadcastAsReadAsync(notificationId, userId, ct);
                await _notifications.SaveChangesAsync(ct);
            }
        }
    }

    public async Task MarkAllAsReadAsync(Guid userId, CancellationToken ct)
    {
        var (items, _) = await _notifications.GetByUserIdAsync(userId, false, 1, int.MaxValue, ct);
        foreach (var item in items)
        {
            if (item.UserId == userId)
            {
                item.IsRead = true;
                item.ReadAt = DateTimeOffset.UtcNow;
            }
            else if (item.UserId == null)
            {
                var alreadyRead = await _notifications.IsBroadcastReadAsync(item.Id, userId, ct);
                if (!alreadyRead)
                {
                    await _notifications.MarkBroadcastAsReadAsync(item.Id, userId, ct);
                }
            }
        }
        await _notifications.SaveChangesAsync(ct);
    }

    public async Task SendPushNotificationAsync(Guid userId, string title, string body, NotificationType type = NotificationType.SYSTEM, string? data = null, DateTimeOffset? scheduledAt = null)
    {
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            Body = body,
            Type = type,
            Data = data,
            ScheduledAt = scheduledAt
        };

        if (scheduledAt.HasValue && scheduledAt.Value > DateTimeOffset.UtcNow)
        {
            notification.IsSent = false;
            await _notifications.AddAsync(notification, CancellationToken.None);
            await _notifications.SaveChangesAsync(CancellationToken.None);
            return;
        }

        notification.IsSent = true;
        notification.SentAt = DateTimeOffset.UtcNow;
        await _notifications.AddAsync(notification, CancellationToken.None);
        await _notifications.SaveChangesAsync(CancellationToken.None);

        var devices = await _userDevices.GetByUserIdAsync(userId, CancellationToken.None);
        var tokens = devices.Select(x => x.FcmToken).ToList();

        if (tokens.Any())
        {
            await _pushService.SendPushAsync(tokens, title, body, type.ToString(), data);
        }
    }

    public async Task AdminSendNotificationAsync(CreateNotificationDto req, CancellationToken ct)
    {
        // Priority: UserIds (group) > UserId (single) > Broadcast (all)

        // Handle group notification (UserIds)
        if (req.UserIds != null && req.UserIds.Length > 0)
        {
            var userIds = req.UserIds.Distinct().ToList();

            if (req.ScheduledAt.HasValue && req.ScheduledAt.Value > DateTimeOffset.UtcNow)
            {
                // Schedule group notification
                await _notifications.AddGroupNotificationAsync(
                    userIds, req.Title, req.Body, req.Type, req.Data, req.ScheduledAt, false, ct);
                await _notifications.SaveChangesAsync(ct);
                return;
            }

            // Send group notification immediately
            await _notifications.AddGroupNotificationAsync(
                userIds, req.Title, req.Body, req.Type, req.Data, null, true, ct);
            await _notifications.SaveChangesAsync(ct);

            // Get tokens for all users in the group
            var groupTokens = new List<string>();
            foreach (var userId in userIds)
            {
                var devices = await _userDevices.GetByUserIdAsync(userId, ct);
                groupTokens.AddRange(devices.Select(x => x.FcmToken));
            }

            // Send push notifications in batches
            if (groupTokens.Any())
            {
                var groupTokenBatches = groupTokens.Chunk(500);
                foreach (var batch in groupTokenBatches)
                {
                    await _pushService.SendPushAsync(batch, req.Title, req.Body, req.Type.ToString(), req.Data);
                }
            }
            return;
        }

        // Handle single user notification
        if (req.UserId.HasValue)
        {
            await SendPushNotificationAsync(req.UserId.Value, req.Title, req.Body, req.Type, req.Data, req.ScheduledAt);
            return;
        }

        // Handle broadcast notification (all users)
        if (req.ScheduledAt.HasValue && req.ScheduledAt.Value > DateTimeOffset.UtcNow)
        {
            await _notifications.AddBroadcastAsync(req.Title, req.Body, req.Type, req.Data, req.ScheduledAt, false, ct);
            await _notifications.SaveChangesAsync(ct);
            return;
        }

        await _notifications.AddBroadcastAsync(req.Title, req.Body, req.Type, req.Data, null, true, ct);
        await _notifications.SaveChangesAsync(ct);

        var allTokens = await _userDevices.GetAllTokensAsync(ct);
        var tokenBatches = allTokens.Chunk(500);
        foreach (var batch in tokenBatches)
        {
            await _pushService.SendPushAsync(batch, req.Title, req.Body, req.Type.ToString(), req.Data);
        }
    }

    public async Task<NotificationDtos.PagedResult<AdminNotificationDto>> GetAdminNotificationsAsync(
        Guid? userId, bool? isSent, int page, int pageSize, CancellationToken ct)
    {
        var (items, total) = await _notifications.SearchAsync(userId, isSent, page, pageSize, ct);
        var totalUsers = await _notifications.GetTotalUsersCountAsync(ct);
        var dtos = new List<AdminNotificationDto>();

        foreach (var x in items)
        {
            int sentCount;
            int readCount;
            if (x.UserId == null)
            {
                sentCount = totalUsers;
                readCount = await _notifications.GetReadCountAsync(x.Id, ct);
            }
            else
            {
                sentCount = 1;
                readCount = x.IsRead ? 1 : 0;
            }

            double ratio = sentCount == 0 ? 0.0 : Math.Round((double)readCount / sentCount * 100.0, 2);

            dtos.Add(new AdminNotificationDto(
                x.Id,
                x.UserId,
                x.Title,
                x.Body,
                x.Type,
                x.Data,
                x.IsSent,
                x.SentAt,
                x.ScheduledAt,
                x.IsRead,
                x.ReadAt,
                x.CreatedAt,
                sentCount,
                readCount,
                ratio
            ));
        }

        return new NotificationDtos.PagedResult<AdminNotificationDto>(page, pageSize, total, dtos);
    }

    public async Task<AdminNotificationDto?> GetAdminNotificationAsync(Guid id, CancellationToken ct)
    {
        var notification = await _notifications.FindByIdAsync(id, ct);
        if (notification == null)
        {
            return null;
        }

        var totalUsers = await _notifications.GetTotalUsersCountAsync(ct);
        int sentCount;
        int readCount;
        if (notification.UserId == null)
        {
            sentCount = totalUsers;
            readCount = await _notifications.GetReadCountAsync(notification.Id, ct);
        }
        else
        {
            sentCount = 1;
            readCount = notification.IsRead ? 1 : 0;
        }

        double ratio = sentCount == 0 ? 0.0 : Math.Round((double)readCount / sentCount * 100.0, 2);

        return new AdminNotificationDto(
            notification.Id,
            notification.UserId,
            notification.Title,
            notification.Body,
            notification.Type,
            notification.Data,
            notification.IsSent,
            notification.SentAt,
            notification.ScheduledAt,
            notification.IsRead,
            notification.ReadAt,
            notification.CreatedAt,
            sentCount,
            readCount,
            ratio
        );
    }

    public async Task<bool> UpdateAdminNotificationAsync(Guid id, UpdateNotificationDto req, CancellationToken ct)
    {
        var notification = await _notifications.FindByIdAsync(id, ct);
        if (notification == null || notification.IsSent)
        {
            return false;
        }

        notification.Title = req.Title;
        notification.Body = req.Body;
        notification.Type = req.Type;
        notification.Data = req.Data;
        notification.ScheduledAt = req.ScheduledAt;

        if (!req.ScheduledAt.HasValue || req.ScheduledAt.Value <= DateTimeOffset.UtcNow)
        {
            notification.ScheduledAt = null;
            notification.IsSent = true;
            notification.SentAt = DateTimeOffset.UtcNow;

            List<string> tokens;
            if (notification.UserId == null)
            {
                tokens = (await _userDevices.GetAllTokensAsync(ct)).ToList();
            }
            else
            {
                var devices = await _userDevices.GetByUserIdAsync(notification.UserId.Value, ct);
                tokens = devices.Select(x => x.FcmToken).ToList();
            }

            if (tokens.Any())
            {
                var tokenBatches = tokens.Chunk(500);
                foreach (var batch in tokenBatches)
                {
                    await _pushService.SendPushAsync(batch, notification.Title, notification.Body, notification.Type.ToString(), notification.Data);
                }
            }
        }
        else
        {
            notification.IsSent = false;
            notification.SentAt = null;
        }

        await _notifications.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAdminNotificationAsync(Guid id, CancellationToken ct)
    {
        var notification = await _notifications.FindByIdAsync(id, ct);
        if (notification == null || notification.IsSent)
        {
            return false;
        }

        await _notifications.DeleteAsync(notification, ct);
        await _notifications.SaveChangesAsync(ct);
        return true;
    }

    public async Task<int> ProcessScheduledNotificationsAsync(CancellationToken ct)
    {
        var dueNotifications = await _notifications.GetPendingNotificationsAsync(DateTimeOffset.UtcNow, 500, ct);
        if (!dueNotifications.Any())
        {
            return 0;
        }

        int processedCount = 0;
        foreach (var notification in dueNotifications)
        {
            try
            {
                List<string> tokens;
                if (notification.UserId == null)
                {
                    tokens = (await _userDevices.GetAllTokensAsync(ct)).ToList();
                }
                else
                {
                    var devices = await _userDevices.GetByUserIdAsync(notification.UserId.Value, ct);
                    tokens = devices.Select(x => x.FcmToken).ToList();
                }

                if (tokens.Any())
                {
                    var tokenBatches = tokens.Chunk(500);
                    foreach (var batch in tokenBatches)
                    {
                        await _pushService.SendPushAsync(batch, notification.Title, notification.Body, notification.Type.ToString(), notification.Data);
                    }
                }

                notification.IsSent = true;
                notification.SentAt = DateTimeOffset.UtcNow;
                processedCount++;
            }
            catch
            {
                // Nếu gửi không thành công thì giữ nguyên trạng thái để retry lần sau.
            }
        }

        await _notifications.SaveChangesAsync(ct);
        return processedCount;
    }
}
