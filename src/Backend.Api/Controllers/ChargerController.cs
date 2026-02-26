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
            return NotFound(new
            {
                success = false,
                message = "Thiết bị không tồn tại."
            });
        }
        return Ok(new { success = true, data = res });
    }
}