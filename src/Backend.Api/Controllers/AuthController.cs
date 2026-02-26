using System.Security.Claims;
using Backend.Application.DTOs.Auth;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    public AuthController(AuthService auth) => _auth = auth;

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest req, CancellationToken ct)
    {
        await _auth.RegisterAsync(req, ct);
        return Ok(new { success = true, message = "Đăng ký thành công. Vui lòng xác thực OTP." });
    }

    [HttpPost("request-otp")]
    public async Task<IActionResult> RequestOtp(RequestOtpRequest req, CancellationToken ct)
    {
        await _auth.RequestOtpAsync(req, ct);
        return Ok(new { success = true, message = "OTP đã được gửi." });
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp(VerifyOtpRequest req, CancellationToken ct)
    {
        await _auth.VerifyOtpAsync(req, ct);
        return Ok(new { success = true, message = "Xác thực OTP thành công." });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req, CancellationToken ct)
    {
        var res = await _auth.LoginAsync(req, ct);
        return Ok(new { success = true, data = res });
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req, CancellationToken ct)
    {
        var userId = GetUserId();
        await _auth.ChangePasswordAsync(userId, req, ct);
        return Ok(new { success = true, message = "Đổi mật khẩu thành công." });
    }

    [HttpPost("forgot-password/request-otp")]
    public async Task<IActionResult> ForgotPasswordRequestOtp(ForgotPasswordRequestOtp req, CancellationToken ct)
    {
        await _auth.ForgotPasswordRequestOtpAsync(req, ct);
        return Ok(new { success = true, message = "OTP đặt lại mật khẩu đã được gửi." });
    }

    [HttpPost("forgot-password/confirm")]
    public async Task<IActionResult> ForgotPasswordConfirm(ForgotPasswordConfirm req, CancellationToken ct)
    {
        await _auth.ForgotPasswordConfirmAsync(req, ct);
        return Ok(new { success = true, message = "Đặt lại mật khẩu thành công." });
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }


}