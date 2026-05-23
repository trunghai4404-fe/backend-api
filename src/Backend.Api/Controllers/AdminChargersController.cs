using Backend.Application.DTOs.Chargers;
using Backend.Application.DTOs.Common;
using Backend.Application.Interfaces;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/admin/chargers")]
[Authorize(Roles = "ADMIN,OPERATOR")]
public class AdminChargersController : ControllerBase
{
    private readonly ChargerService _chargers;
    private readonly IChargerHeartbeatRepository _heartbeats;

    public AdminChargersController(ChargerService chargers, IChargerHeartbeatRepository heartbeats)
    {
        _chargers = chargers;
        _heartbeats = heartbeats;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] Guid? stationId,
        [FromQuery] ChargerStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default
    )
    {
        var res = await _chargers.ListAsync(search, stationId, status, page, pageSize, ct);
        return Ok(ApiResponse.Ok(res));
    }

    /// <summary>
    /// Lấy snapshot giám sát real-time toàn bộ charger: trạng thái, online/offline,
    /// phiên đang sạc (nếu có) và telemetry mới nhất (nếu có).
    /// </summary>
    [HttpGet("monitoring")]
    public async Task<IActionResult> Monitoring(CancellationToken ct)
    {
        var res = await _chargers.GetMonitoringAsync(ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var res = await _chargers.GetStatusSummaryAsync(ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _chargers.GetByIdAsync(id, ct);

        if (res == null)
            return NotFound(ApiResponse.Fail("Thiết bị không tồn tại", "NOT_FOUND"));
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateChargerRequest req, CancellationToken ct)
    {
        var res = await _chargers.CreateAsync(req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateChargerRequest req, CancellationToken ct)
    {
        var res = await _chargers.UpdateAsync(id, req, ct);
        return Ok(new
        {
            success = true,
            data = res
        });

    }

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateChargerStatusRequest req, CancellationToken ct)
    {
        await _chargers.UpdateStatusAsync(id, req, ct);
        return Ok(ApiResponse.Ok("Cập nhật trạng thái thành công."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _chargers.SoftDeleteAsync(id, ct);
        return Ok(ApiResponse.Ok("Xóa thiết bị thành công."));
    }

    [HttpGet("{id:guid}/heartbeats")]
    public async Task<IActionResult> GetHeartbeats(
    Guid id,
    [FromQuery] DateTimeOffset? from,
    [FromQuery] DateTimeOffset? to,
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 50,
    CancellationToken ct = default)
    {
        var charger = await _chargers.GetByIdAsync(id, ct);
        if (charger == null) return NotFound();
        var (items, total) = await _heartbeats.GetByChargerAsync(
            id, from, to, page, pageSize, ct);
        var dtos = items.Select(h => new ChargerHeartbeatDto(
            h.Id, new DateTimeOffset(h.Ts, TimeSpan.Zero),
            h.FirmwareVersion, h.IpAddress
        )).ToList();
        return Ok(ApiResponse.Ok(new ChargerHeartbeatListResponse(dtos, total, page, pageSize)));
    }
    [HttpGet("stations/{stationId:guid}")]
    public async Task<IActionResult> ListByStation(
        Guid stationId,
        [FromQuery] Backend.Domain.Enums.ChargerStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var res = await _chargers.ListByStationAsync(stationId, status, page, pageSize, ct);
        return Ok(ApiResponse.Ok(res));
    }

}