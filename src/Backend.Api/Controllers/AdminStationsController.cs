using Backend.Application.DTOs.Stations;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/admin/stations")]
[Authorize(Roles = "ADMIN,OPERATOR")]
public class AdminStationsController : ControllerBase
{
    private readonly StationService _stations;

    public AdminStationsController(StationService stations) => _stations = stations;

    [HttpPost]
    public async Task<IActionResult> Create(CreateStationRequest req, CancellationToken ct)
    {
        var res = await _stations.CreateAsync(req, ct);
        return Ok(new { success = true, data = res });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateStationRequest req, CancellationToken ct)
    {
        var res = await _stations.UpdateAsync(id, req, ct);
        return Ok(new { success = true, data = res });
    }

    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateStationStatusRequest req, CancellationToken ct)
    {
        await _stations.UpdateStatusAsync(id, req, ct);
        return Ok(new { success = true, message = "Cap nhat trang thai station thanh cong." });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _stations.SoftDeleteAsync(id, ct);
        return Ok(new { success = true, message = "Xoa mem station thanh cong." });
    }
}

