using Backend.Application.DTOs.Admin;
using Backend.Application.DTOs.Common;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/admin/notifications")]
[Authorize(Roles = "ADMIN")]
public class AdminNotificationsController : ControllerBase
{
    private readonly NotificationService _notifications;

    public AdminNotificationsController(NotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpPost]
    public async Task<IActionResult> CreateNotification(CreateNotificationDto req, CancellationToken ct)
    {
        await _notifications.AdminSendNotificationAsync(req, ct);

        string msg;
        if (req.UserIds != null && req.UserIds.Length > 0)
        {
            msg = req.ScheduledAt.HasValue && req.ScheduledAt.Value > DateTimeOffset.UtcNow
                ? $"Đã lên lịch gửi thông báo cho {req.UserIds.Length} người dùng."
                : $"Đã gửi thông báo cho {req.UserIds.Length} người dùng.";
        }
        else if (req.UserId.HasValue)
        {
            msg = "Gửi thông báo cho người dùng thành công.";
        }
        else
        {
            msg = req.ScheduledAt.HasValue && req.ScheduledAt.Value > DateTimeOffset.UtcNow
                ? "Đã lên lịch gửi thông báo Broadcast cho tất cả người dùng."
                : "Đã gửi thông báo Broadcast cho tất cả người dùng.";
        }

        return Ok(ApiResponse.Ok(msg));
    }

    [HttpGet]
    public async Task<IActionResult> GetNotifications(
        Guid? userId,
        bool? isSent,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await _notifications.GetAdminNotificationsAsync(userId, isSent, page, pageSize, ct);
        return Ok(ApiResponse.Ok(result));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetNotification(Guid id, CancellationToken ct)
    {
        var notification = await _notifications.GetAdminNotificationAsync(id, ct);
        if (notification == null)
        {
            return NotFound(ApiResponse.Fail("Thông báo không tồn tại."));
        }

        return Ok(ApiResponse.Ok(notification));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateNotification(Guid id, UpdateNotificationDto req, CancellationToken ct)
    {
        var updated = await _notifications.UpdateAdminNotificationAsync(id, req, ct);
        if (!updated)
        {
            return BadRequest(ApiResponse.Fail("Không thể cập nhật thông báo đã gửi hoặc thông báo không tồn tại."));
        }

        return Ok(ApiResponse.Ok("Cập nhật thông báo thành công."));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteNotification(Guid id, CancellationToken ct)
    {
        var deleted = await _notifications.DeleteAdminNotificationAsync(id, ct);
        if (!deleted)
        {
            return BadRequest(ApiResponse.Fail("Không thể xóa thông báo đã gửi hoặc thông báo không tồn tại."));
        }

        return Ok(ApiResponse.Ok("Đã xóa thông báo chưa gửi."));
    }
}
