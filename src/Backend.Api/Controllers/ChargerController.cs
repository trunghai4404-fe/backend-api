using Backend.Application.DTOs.Common;
using Backend.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/chargers")]
public class ChargersController : ControllerBase
{
    private readonly ChargerService _chargers;

    public ChargersController(ChargerService chargers)
    {
        _chargers = chargers;
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _chargers.GetByIdAsync(id, ct);

        if (res == null)
        {
            return NotFound(ApiResponse.Fail("Thiết bị không tồn tại.", "NOT_FOUND"));
        }
        return Ok(ApiResponse.Ok(res));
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