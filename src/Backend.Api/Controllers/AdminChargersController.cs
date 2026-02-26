using System.Reflection.Metadata.Ecma335;
using Backend.Application.DTOs.Chargers;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/admin/chargers")]
[Authorize(Roles = "ADMIN, OPERATOR")]
public class AdminChargersController : ControllerBase
{
    private readonly ChargerService _chargers;

    public AdminChargersController(ChargerService chargers)
    {
        _chargers = chargers;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] ChargerStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default
    )
    {
        var res = await _chargers.ListAsync(search, status, page, pageSize, ct);
        return Ok(new { success = true, data = res });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _chargers.GetByIdAsync(id, ct);

        if (res == null)
            return NotFound(new
            {
                success = false,
                message = "Thiết bị không tồn tại"
            });
        return Ok(new { success = true, data = res });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateChargerRequest req, CancellationToken ct)
    {
        var res = await _chargers.CreateAsync(req, ct);
        return Ok(new
        {
            success = true,
            data = res
        });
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
        return Ok(new
        {
            success = true,
            message = "Cập nhật trạng thái thành công."
        });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _chargers.SoftDeleteAsync(id, ct);
        return Ok(new
        {
            success = true,
            message = "Xóa thiết bị thành công."
        });
    }

}