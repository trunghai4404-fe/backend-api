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

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _stations.GetByIdAsync(id, ct);
        return Ok(new { success = true, data = res });
    }
}

