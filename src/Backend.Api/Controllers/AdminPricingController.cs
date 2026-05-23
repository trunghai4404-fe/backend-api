using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.Pricing;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN,OPERATOR")]
public class AdminPricingController : ControllerBase
{
    private readonly PricingService _pricing;

    public AdminPricingController(PricingService pricing)
    {
        _pricing = pricing;
    }

    [HttpGet("api/v1/admin/pricing-rules")]
    public async Task<IActionResult> ListRules(
        [FromQuery] PricingRuleType? ruleType,
        [FromQuery] PricingScopeType? scopeType,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var res = await _pricing.SearchRulesAsync(ruleType, scopeType, stationId, chargerId, isActive, page, pageSize, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("api/v1/admin/pricing-rules/{id:guid}")]
    public async Task<IActionResult> GetRule(Guid id, CancellationToken ct)
    {
        var res = await _pricing.GetRuleAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Pricing rule không tồn tại.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/pricing-rules")]
    public async Task<IActionResult> CreateRule([FromBody] UpsertPricingRuleRequest req, CancellationToken ct)
    {
        var res = await _pricing.CreateRuleAsync(req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPut("api/v1/admin/pricing-rules/{id:guid}")]
    public async Task<IActionResult> UpdateRule(Guid id, [FromBody] UpsertPricingRuleRequest req, CancellationToken ct)
    {
        var res = await _pricing.UpdateRuleAsync(id, req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPatch("api/v1/admin/pricing-rules/{id:guid}/active")]
    public async Task<IActionResult> SetRuleActive(Guid id, [FromBody] UpdatePricingRuleActiveRequest req, CancellationToken ct)
    {
        await _pricing.SetRuleActiveAsync(id, req.IsActive, ct);
        return Ok(ApiResponse.Ok("Cập nhật trạng thái pricing rule thành công."));
    }

    [HttpDelete("api/v1/admin/pricing-rules/{id:guid}")]
    public async Task<IActionResult> DeleteRule(Guid id, CancellationToken ct)
    {
        await _pricing.DeleteRuleAsync(id, ct);
        return Ok(ApiResponse.Ok("Xóa pricing rule thành công."));
    }

    [HttpPost("api/v1/admin/pricing-rules/{id:guid}/clone")]
    public async Task<IActionResult> CloneRule(Guid id, [FromBody] ClonePricingRuleRequest req, CancellationToken ct)
    {
        var res = await _pricing.CloneRuleAsync(id, req.Name, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("api/v1/admin/pricing-rules/{ruleId:guid}/time-windows")]
    public async Task<IActionResult> GetTimeWindows(Guid ruleId, CancellationToken ct)
    {
        var res = await _pricing.GetTimeWindowsAsync(ruleId, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/pricing-rules/{ruleId:guid}/time-windows")]
    public async Task<IActionResult> CreateTimeWindow(Guid ruleId, [FromBody] UpsertPricingTimeWindowRequest req, CancellationToken ct)
    {
        var res = await _pricing.CreateTimeWindowAsync(ruleId, req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("api/v1/admin/pricing-time-windows/{id:guid}")]
    public async Task<IActionResult> GetTimeWindow(Guid id, CancellationToken ct)
    {
        var res = await _pricing.GetTimeWindowAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Khung giờ pricing không tồn tại.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPut("api/v1/admin/pricing-time-windows/{id:guid}")]
    public async Task<IActionResult> UpdateTimeWindow(Guid id, [FromBody] UpsertPricingTimeWindowRequest req, CancellationToken ct)
    {
        var res = await _pricing.UpdateTimeWindowAsync(id, req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpDelete("api/v1/admin/pricing-time-windows/{id:guid}")]
    public async Task<IActionResult> DeleteTimeWindow(Guid id, CancellationToken ct)
    {
        await _pricing.DeleteTimeWindowAsync(id, ct);
        return Ok(ApiResponse.Ok("Xóa khung giờ pricing thành công."));
    }

    [HttpGet("api/v1/admin/pricing-rules/{ruleId:guid}/occupancy-rules")]
    public async Task<IActionResult> GetOccupancyRules(Guid ruleId, CancellationToken ct)
    {
        var res = await _pricing.GetOccupancyRulesAsync(ruleId, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/pricing-rules/{ruleId:guid}/occupancy-rules")]
    public async Task<IActionResult> CreateOccupancyRule(Guid ruleId, [FromBody] UpsertPricingOccupancyRuleRequest req, CancellationToken ct)
    {
        var res = await _pricing.CreateOccupancyRuleAsync(ruleId, req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("api/v1/admin/pricing-occupancy-rules/{id:guid}")]
    public async Task<IActionResult> GetOccupancyRule(Guid id, CancellationToken ct)
    {
        var res = await _pricing.GetOccupancyRuleAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Occupancy pricing rule không tồn tại.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPut("api/v1/admin/pricing-occupancy-rules/{id:guid}")]
    public async Task<IActionResult> UpdateOccupancyRule(Guid id, [FromBody] UpsertPricingOccupancyRuleRequest req, CancellationToken ct)
    {
        var res = await _pricing.UpdateOccupancyRuleAsync(id, req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpDelete("api/v1/admin/pricing-occupancy-rules/{id:guid}")]
    public async Task<IActionResult> DeleteOccupancyRule(Guid id, CancellationToken ct)
    {
        await _pricing.DeleteOccupancyRuleAsync(id, ct);
        return Ok(ApiResponse.Ok("Xóa occupancy pricing rule thành công."));
    }

    [HttpGet("api/v1/admin/pricing-rules/{ruleId:guid}/holidays")]
    public async Task<IActionResult> GetHolidays(Guid ruleId, CancellationToken ct)
    {
        var res = await _pricing.GetHolidaysAsync(ruleId, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/pricing-rules/{ruleId:guid}/holidays")]
    public async Task<IActionResult> CreateHoliday(Guid ruleId, [FromBody] UpsertPricingHolidayRequest req, CancellationToken ct)
    {
        var res = await _pricing.CreateHolidayAsync(ruleId, req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("api/v1/admin/pricing-holidays/{id:guid}")]
    public async Task<IActionResult> GetHoliday(Guid id, CancellationToken ct)
    {
        var res = await _pricing.GetHolidayAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Holiday pricing không tồn tại.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPut("api/v1/admin/pricing-holidays/{id:guid}")]
    public async Task<IActionResult> UpdateHoliday(Guid id, [FromBody] UpsertPricingHolidayRequest req, CancellationToken ct)
    {
        var res = await _pricing.UpdateHolidayAsync(id, req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpDelete("api/v1/admin/pricing-holidays/{id:guid}")]
    public async Task<IActionResult> DeleteHoliday(Guid id, CancellationToken ct)
    {
        await _pricing.DeleteHolidayAsync(id, ct);
        return Ok(ApiResponse.Ok("Xóa holiday pricing thành công."));
    }

    [HttpPost("api/v1/admin/pricing/preview")]
    public async Task<IActionResult> Preview([FromBody] PricingPreviewRequest req, CancellationToken ct)
    {
        var res = await _pricing.PreviewAsync(req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [Authorize(Roles = "ADMIN")]
    [HttpGet("api/v1/admin/pricing-calculation-logs")]
    public async Task<IActionResult> ListLogs(
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        [FromQuery] Guid? userId,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var res = await _pricing.SearchLogsAsync(stationId, chargerId, userId, fromDate, toDate, page, pageSize, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [Authorize(Roles = "ADMIN")]
    [HttpGet("api/v1/admin/pricing-calculation-logs/{id:guid}")]
    public async Task<IActionResult> GetLog(Guid id, CancellationToken ct)
    {
        var res = await _pricing.GetLogAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Pricing calculation log không tồn tại.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPatch("api/v1/admin/stations/{stationId:guid}/dynamic-pricing")]
    public async Task<IActionResult> SetStationDynamicPricing(Guid stationId, [FromBody] UpdateDynamicPricingRequest req, CancellationToken ct)
    {
        await _pricing.SetStationDynamicPricingAsync(stationId, req.Enabled, ct);
        return Ok(ApiResponse.Ok("Cập nhật dynamic pricing cho trạm thành công."));
    }

    [HttpPatch("api/v1/admin/chargers/{chargerId:guid}/dynamic-pricing")]
    public async Task<IActionResult> SetChargerDynamicPricing(Guid chargerId, [FromBody] UpdateDynamicPricingRequest req, CancellationToken ct)
    {
        await _pricing.SetChargerDynamicPricingAsync(chargerId, req.Enabled, ct);
        return Ok(ApiResponse.Ok("Cập nhật dynamic pricing cho trụ thành công."));
    }
}
