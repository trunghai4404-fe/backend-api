using Backend.Application.DTOs.Notifications;
using Backend.Application.DTOs.Users;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;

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

    public async Task<PagedResult<NotificationDto>> GetMyNotificationsAsync(
        Guid userId, bool? isRead, int page, int pageSize, CancellationToken ct)
    {
        var (items, total) = await _notifications.GetByUserIdAsync(userId, isRead, page, pageSize, ct);
        var dtos = items.Select(x => new NotificationDto(
            x.Id,
            x.Title,
            x.Body,
            x.Type,
            x.Data,
            x.IsRead,
            x.ReadAt,
            x.CreatedAt
        )).ToList();

        return new PagedResult<NotificationDto>(page, pageSize, total, dtos);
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
        if (notif != null && notif.UserId == userId && !notif.IsRead)
        {
            notif.IsRead = true;
            notif.ReadAt = DateTimeOffset.UtcNow;
            await _notifications.SaveChangesAsync(ct);
        }
    }

    public async Task MarkAllAsReadAsync(Guid userId, CancellationToken ct)
    {
        var (items, _) = await _notifications.GetByUserIdAsync(userId, false, 1, int.MaxValue, ct);
        foreach (var item in items)
        {
            item.IsRead = true;
            item.ReadAt = DateTimeOffset.UtcNow;
        }
        await _notifications.SaveChangesAsync(ct);
    }

    public async Task SendPushNotificationAsync(Guid userId, string title, string body, Backend.Domain.Enums.NotificationType type = Backend.Domain.Enums.NotificationType.SYSTEM, string? data = null)
    {
        // 1. Save to database
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = title,
            Body = body,
            Type = type,
            Data = data
        };
        await _notifications.AddAsync(notification, CancellationToken.None);
        await _notifications.SaveChangesAsync(CancellationToken.None);

        // 2. Fetch user devices
        var devices = await _userDevices.GetByUserIdAsync(userId, CancellationToken.None);
        var tokens = devices.Select(x => x.FcmToken).ToList();

        // 3. Push to Firebase
        if (tokens.Any())
        {
            await _pushService.SendPushAsync(tokens, title, body, type.ToString(), data);
        }
    }

    public async Task AdminSendNotificationAsync(Backend.Application.DTOs.Admin.CreateNotificationDto req, CancellationToken ct)
    {
        if (req.UserId.HasValue)
        {
            // Send to specific user
            await SendPushNotificationAsync(req.UserId.Value, req.Title, req.Body, req.Type, req.Data);
        }
        else
        {
            // Broadcast to ALL users
            // 1. Add to DB for all users
            await _notifications.AddBroadcastAsync(req.Title, req.Body, req.Type, req.Data, ct);
            await _notifications.SaveChangesAsync(ct);

            // 2. Get all FCM tokens
            var allTokens = await _userDevices.GetAllTokensAsync(ct);

            // 3. Push in batches of 500 (Firebase limit per multicast is 500, but FirebaseAdmin SDK usually handles it, though it's safer to chunk)
            var tokenBatches = allTokens.Chunk(500);
            foreach (var batch in tokenBatches)
            {
                await _pushService.SendPushAsync(batch, req.Title, req.Body, req.Type.ToString(), req.Data);
            }
        }
    }
}
