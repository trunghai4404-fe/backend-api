using System.Security.Claims;
using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.Vehicles;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

/// <summary>
/// API danh sách xe điện và tính toán hành trình thông minh.
/// </summary>
[ApiController]
[Route("api/v1/vehicles")]
public class VehiclesController : ControllerBase
{
    private readonly VehicleService _vehicleService;

    public VehiclesController(VehicleService vehicleService)
    {
        _vehicleService = vehicleService;
    }

    // ─────────────────────────────────────────────
    // PUBLIC – không cần đăng nhập
    // ─────────────────────────────────────────────

    /// <summary>
    /// Lấy toàn bộ danh sách xe điện được hỗ trợ (có thể lọc theo hãng).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? brand, CancellationToken ct)
    {
        var result = string.IsNullOrWhiteSpace(brand)
            ? await _vehicleService.GetAllVehiclesAsync(ct)
            : await _vehicleService.GetByBrandAsync(brand, ct);

        return Ok(ApiResponse.Ok(result));
    }

    /// <summary>
    /// Lấy thông tin chi tiết một mẫu xe theo Id.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.GetByIdAsync(id, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
    }

    /// <summary>
    /// Tính lượng điện/chi phí cần sạc cho hành trình dựa trên xe và giá điện cụ thể.
    /// Dùng khi chưa ở trụ sạc nào (để hiển thị gợi ý trước).
    /// </summary>
    [HttpPost("{vehicleId:guid}/journey-calc")]
    public async Task<IActionResult> CalcJourneyByVehicle(
        Guid vehicleId,
        [FromBody] JourneyCalcWithPriceRequest req,
        CancellationToken ct)
    {
        try
        {
            var calcReq = new JourneyCalcRequest(req.DistanceKm, req.CurrentBatteryPct, req.SafetyBufferPct);
            var result = await _vehicleService.CalculateJourneyByVehicleAsync(vehicleId, req.PricePerKwh, calcReq, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "CALC_ERROR"));
        }
    }

    // ─────────────────────────────────────────────
    // AUTHENTICATED – cần đăng nhập
    // ─────────────────────────────────────────────

    /// <summary>
    /// Cập nhật xe của người dùng (PATCH /api/v1/users/me/vehicle).
    /// Gửi null VehicleModelId để bỏ chọn xe.
    /// </summary>
    [HttpPatch("/api/v1/users/me/vehicle")]
    [Authorize]
    public async Task<IActionResult> UpdateMyVehicle(
        [FromBody] UpdateMyVehicleRequest req,
        CancellationToken ct)
    {
        try
        {
            var message = await _vehicleService.UpdateMyVehicleAsync(GetUserId(), req, ct);
            return Ok(ApiResponse.Ok(message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "UPDATE_ERROR"));
        }
    }

    /// <summary>
    /// Tính hành trình thông minh tại trụ sạc cụ thể (dùng xe đã lưu trong profile).
    /// App gọi sau khi lấy khoảng cách từ Google Maps.
    /// </summary>
    [HttpPost("/api/v1/chargers/{chargerId:guid}/journey-calc")]
    [Authorize]
    public async Task<IActionResult> CalcJourneyAtCharger(
        Guid chargerId,
        [FromBody] JourneyCalcRequest req,
        CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.CalculateJourneyAsync(GetUserId(), chargerId, req, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "CALC_ERROR"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "BAD_REQUEST"));
        }
    }

    /// <summary>
    /// Tính hành trình thông minh khi CHƯA ở trạm sạc.
    /// Gửi kèm danh sách waypoints (polyline từ Google Maps Directions API) để hệ thống
    /// tự động tìm trạm sạc AVAILABLE gần nhất trên tuyến đường và gợi ý cho người dùng.
    /// </summary>
    /// <remarks>
    /// **Luồng tích hợp:**
    /// 1. App lấy route từ Google Maps Directions API → nhận polyline points
    /// 2. Gọi endpoint này với `waypoints` là danh sách lat/lng dọc tuyến
    /// 3. Response trả về `suggestedStation` – trạm sạc gần nhất trên tuyến đường
    /// 4. App hiển thị gợi ý + chi phí ước tính cho người dùng
    /// </remarks>
    [HttpPost("/api/v1/journey-calc")]
    [Authorize]
    public async Task<IActionResult> CalcJourneyOnRoute(
        [FromBody] JourneyCalcOnRouteRequest req,
        CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.CalculateJourneyOnRouteAsync(GetUserId(), req, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "CALC_ERROR"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "BAD_REQUEST"));
        }
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}

/// <summary>DTO riêng cho calc không gắn với trụ cụ thể (cần truyền thêm giá điện)</summary>
public record JourneyCalcWithPriceRequest(
    double DistanceKm,
    double CurrentBatteryPct,
    decimal PricePerKwh,
    double SafetyBufferPct = 15
);
