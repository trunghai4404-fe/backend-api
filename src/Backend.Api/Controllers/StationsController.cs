using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/stations")]
public class StationsController : ControllerBase
{
    private readonly StationService _stations;

    public StationsController(StationService stations) => _stations = stations;

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] StationStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var res = await _stations.ListAsync(search, status, page, pageSize, ct);
        return Ok(new { success = true, data = res });
    }

    /// <summary>
    /// Tìm các trạm sạc ACTIVE gần một tọa độ, sắp xếp tăng dần theo khoảng cách.
    /// </summary>
    /// <param name="lat">Vĩ độ điểm hiện tại (bắt buộc, -90 đến 90)</param>
    /// <param name="lng">Kinh độ điểm hiện tại (bắt buộc, -180 đến 180)</param>
    /// <param name="radiusKm">Bán kính tìm kiếm km (mặc định 10, tối đa 200)</param>
    /// <param name="limit">Số kết quả tối đa trả về (mặc định 20, tối đa 50)</param>
    [HttpGet("nearby")]
    public async Task<IActionResult> Nearby(
        [FromQuery] double? lat,
        [FromQuery] double? lng,
        [FromQuery] double radiusKm = 10,
        [FromQuery] int limit = 20,
        CancellationToken ct = default)
    {
        if (lat is null || lng is null)
            return BadRequest(new { success = false, message = "lat và lng là bắt buộc." });

        var res = await _stations.GetNearbyAsync(lat.Value, lng.Value, radiusKm, limit, ct);
        return Ok(new { success = true, data = res });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _stations.GetByIdAsync(id, ct);
        return Ok(new { success = true, data = res });
    }
}
