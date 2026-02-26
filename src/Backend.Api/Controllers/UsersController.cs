using System.Security.Claims;
using Backend.Application.DTOs.Users;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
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
    public UsersController(UserService users, AuthService auth)
    {
        _auth = auth;
        _users = users;
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = GetUserId();
        var res = await _users.GetMeAsync(userId, ct);
        return Ok(new { success = true, data = res });
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(UpdateMyProfileRequest req, CancellationToken ct)
    {
        var userId = GetUserId();

        await _users.UpdateMeAsync(userId, req, ct);
        return Ok(new { success = true, message = "Đã gửi yêu cầu cập nhật. Vui lòng xác thực OTP để hoàn tất." });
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
        return Ok(new { success = true, message = "Đổi email thành công." });
    }
    [Authorize]
    [HttpPost("me/verify-phone-change")]
    public async Task<IActionResult> VerifyChangePhone(VerifyPhoneChangeRequest req, CancellationToken ct)
    {
        var userId = GetUserId();
        await _auth.VerifyPhoneChangeAsync(userId, req.Code, ct);
        return Ok(new { success = true, message = "Đổi số điện thoại thành công." });
    }

}
