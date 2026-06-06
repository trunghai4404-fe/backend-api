using System.Security.Claims;
using Backend.Application.DTOs.Auth;
using Backend.Application.DTOs.Common;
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
        return Ok(ApiResponse.Ok("Đăng ký thành công. Vui lòng xác thực OTP."));
    }

    [HttpPost("request-otp")]
    public async Task<IActionResult> RequestOtp(RequestOtpRequest req, CancellationToken ct)
    {
        await _auth.RequestOtpAsync(req, ct);
        return Ok(ApiResponse.Ok("OTP đã được gửi."));
    }

    [HttpPost("verify-otp")]
    public async Task<IActionResult> VerifyOtp(VerifyOtpRequest req, CancellationToken ct)
    {
        await _auth.VerifyOtpAsync(req, ct);
        return Ok(ApiResponse.Ok("Xác thực OTP thành công."));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest req, CancellationToken ct)
    {
        var res = await _auth.LoginAsync(req, ct);
        return Ok(new { success = res.Success, data = res.Data, message = res.Message, errorCode = res.ErrorCode });
    }

    [HttpPost("google-login")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.IdToken))
        {
            return BadRequest(ApiResponse.Fail("Token Google không được để trống", "REQUIRED_FIELD"));
        }

        try
        {
            var res = await _auth.GoogleLoginAsync(req, ct);
            if (!res.Success)
            {
                if (res.ErrorCode == "ACCOUNT_LOCKED")
                {
                    return StatusCode(StatusCodes.Status403Forbidden, res);
                }
                if (res.ErrorCode == "EMAIL_NOT_VERIFIED")
                {
                    return BadRequest(res);
                }
                return Unauthorized(res);
            }
            return Ok(new { success = res.Success, data = res.Data, message = res.Message, errorCode = res.ErrorCode });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Google Login Endpoint Error]: {ex.Message}");
            return StatusCode(StatusCodes.Status500InternalServerError, ApiResponse.Fail("Lỗi hệ thống khi xử lý đăng nhập Google", "SERVER_ERROR"));
        }
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest req, CancellationToken ct)
    {
        var userId = GetUserId();
        await _auth.ChangePasswordAsync(userId, req, ct);
        return Ok(ApiResponse.Ok("Đổi mật khẩu thành công."));
    }

    [HttpPost("forgot-password/request-otp")]
    public async Task<IActionResult> ForgotPasswordRequestOtp(ForgotPasswordRequestOtp req, CancellationToken ct)
    {
        await _auth.ForgotPasswordRequestOtpAsync(req, ct);
        return Ok(ApiResponse.Ok("OTP đặt lại mật khẩu đã được gửi."));
    }

    [HttpPost("forgot-password/confirm")]
    public async Task<IActionResult> ForgotPasswordConfirm(ForgotPasswordConfirm req, CancellationToken ct)
    {
        await _auth.ForgotPasswordConfirmAsync(req, ct);
        return Ok(ApiResponse.Ok("Đặt lại mật khẩu thành công."));
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }


}