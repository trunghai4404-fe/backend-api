using System.Security.Claims;
using Backend.Application.DTOs.Bookings;
using Backend.Application.DTOs.Common;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

/// <summary>
/// API quản lý đặt chỗ trước (Smart Booking).
/// Bao gồm: tạo booking, hủy booking, xem booking hiện tại, quét QR vào phiên sạc.
/// </summary>
[ApiController]
[Route("api/v1/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly BookingService _bookingService;

    public BookingsController(BookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>
    /// Đặt chỗ trước một trụ sạc.
    /// Hệ thống sẽ trừ tiền cọc booking từ ví và chuyển trụ sang trạng thái RESERVED.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequest req, CancellationToken ct)
    {
        try
        {
            var result = await _bookingService.CreateBookingAsync(GetUserId(), req, ct);
            return Ok(ApiResponse.Ok(result, $"Đặt chỗ thành công! Bạn có {(result.ExpiryTime - result.StartTime).TotalMinutes:F0} phút để đến trụ sạc."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "BOOKING_ERROR"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Lấy booking Pending hiện tại của người dùng (nếu có).
    /// </summary>
    [HttpGet("me/active")]
    public async Task<IActionResult> GetMyActiveBooking(CancellationToken ct)
    {
        var result = await _bookingService.GetMyActiveBookingAsync(GetUserId(), ct);
        if (result == null)
            return Ok(ApiResponse<object?>.Ok(null, "Bạn không có lịch đặt chỗ nào đang chờ."));

        return Ok(ApiResponse.Ok(result));
    }

    /// <summary>
    /// Hủy booking đang Pending.
    /// Lưu ý: tiền cọc booking sẽ KHÔNG được hoàn lại khi tự hủy.
    /// </summary>
    [HttpDelete("{bookingId:guid}")]
    public async Task<IActionResult> CancelBooking(Guid bookingId, CancellationToken ct)
    {
        try
        {
            await _bookingService.CancelBookingAsync(GetUserId(), bookingId, ct);
            return Ok(ApiResponse.Ok("Đã hủy booking thành công. Lưu ý: tiền cọc booking không được hoàn lại."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "BOOKING_ERROR"));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Quét mã QR tại trụ sạc — API cửa ngõ quyết định người dùng có được vào phiên sạc không.
    /// Xác thực: vị trí GPS (trong vòng 200m), mã QR hợp lệ (HMAC-TOTP 5s), trạng thái trụ.
    /// </summary>
    [HttpPost("scan-qr")]
    public async Task<IActionResult> ScanQr([FromBody] QrScanRequest req, CancellationToken ct)
    {
        var result = await _bookingService.ScanQrAsync(GetUserId(), req, ct);

        if (result.Status == "SUCCESS")
            return Ok(ApiResponse.Ok(result));

        return BadRequest(ApiResponse.Fail(result.Message ?? "Lỗi quét QR", "QR_ERROR"));
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
