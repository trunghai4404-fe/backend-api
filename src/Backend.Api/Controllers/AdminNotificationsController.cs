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
        
        var msg = req.UserId.HasValue 
            ? "Gửi thông báo cho người dùng thành công." 
            : "Đã gửi thông báo Broadcast cho tất cả người dùng.";
            
        return Ok(ApiResponse.Ok(msg));
    }
}
