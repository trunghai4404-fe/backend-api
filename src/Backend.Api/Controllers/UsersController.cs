using System.Security.Claims;
using Backend.Application.DTOs.Users;
using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.ChargingSessions;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Backend.Application.DTOs.Auth;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly UserService _users;
    private readonly AuthService _auth;
    private readonly ChargingSessionService _sessions;
    private readonly NotificationService _notifications;

    public UsersController(UserService users, AuthService auth, ChargingSessionService sessions, NotificationService notifications)
    {
        _auth = auth;
        _users = users;
        _sessions = sessions;
        _notifications = notifications;
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = GetUserId();
        var res = await _users.GetMeAsync(userId, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(UpdateMyProfileRequest req, CancellationToken ct)
    {
        var userId = GetUserId();

        await _users.UpdateMeAsync(userId, req, ct);
        return Ok(ApiResponse.Ok("Đã gửi yêu cầu cập nhật. Vui lòng xác thực OTP để hoàn tất."));
    }

    [HttpPost("me/avatar")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadMyAvatar(IFormFile file, CancellationToken ct)
    {
        try
        {
            var res = await _users.UploadMyAvatarAsync(GetUserId(), file, ct);
            return Ok(ApiResponse.Ok(res, "Cập nhật ảnh đại diện thành công."));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "INVALID_FILE"));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
    }

    [HttpDelete("me/avatar")]
    public async Task<IActionResult> RemoveMyAvatar(CancellationToken ct)
    {
        try
        {
            var res = await _users.RemoveMyAvatarAsync(GetUserId(), ct);
            return Ok(ApiResponse.Ok(res, "Đã gỡ ảnh đại diện."));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
    }

    [HttpGet("me/charging-sessions")]
    public async Task<IActionResult> GetMyChargingSessions(
        [FromQuery] SessionState? state,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var userId = GetUserId();
        var res = await _sessions.ListMySessionsAsync(userId, state, from, to, page, pageSize, ct);
        return Ok(ApiResponse.Ok(res));
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }


    [Authorize]
    [HttpPost("me/verify-email-change")]
    public async Task<IActionResult> VerifyEmailChange(
    VerifyEmailChangeRequest req,
    CancellationToken ct)
    {
        var userId = GetUserId();
        await _auth.VerifyEmailChangeAsync(userId, req.Code, ct);
        return Ok(ApiResponse.Ok("Đổi email thành công."));
    }
    [Authorize]
    [HttpPost("me/verify-phone-change")]
    public async Task<IActionResult> VerifyChangePhone(VerifyPhoneChangeRequest req, CancellationToken ct)
    {
        var userId = GetUserId();
        await _auth.VerifyPhoneChangeAsync(userId, req.Code, ct);
        return Ok(ApiResponse.Ok("Đổi số điện thoại thành công."));
    }

    [HttpGet("me/devices")]
    public async Task<IActionResult> GetMyDevices(CancellationToken ct)
    {
        var userId = GetUserId();
        var devices = await _notifications.GetMyDevicesAsync(userId, ct);
        return Ok(ApiResponse.Ok(devices));
    }

    [HttpPost("me/devices")]
    public async Task<IActionResult> BindDevice(BindDeviceDto req, CancellationToken ct)
    {
        var userId = GetUserId();
        await _notifications.BindDeviceAsync(userId, req, ct);
        return Ok(ApiResponse.Ok("Device bound successfully."));
    }

    [HttpDelete("me/devices/{fcmToken}")]
    public async Task<IActionResult> UnbindDevice(string fcmToken, CancellationToken ct)
    {
        await _notifications.UnbindDeviceAsync(fcmToken, ct);
        return Ok(ApiResponse.Ok("Device unbound successfully."));
    }

}
