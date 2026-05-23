using Backend.Application.DTOs.ChargingSessions;
using Backend.Application.DTOs.Common;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Backend.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/charging-sessions")]
public class ChargingSessionsController : ControllerBase
{
    private readonly ChargingSessionService _sessions;
    private readonly CommandService _commands;

    public ChargingSessionsController(ChargingSessionService sessions, CommandService commands)
    {
        _sessions = sessions;
        _commands = commands;
    }


    [HttpGet]
    [Authorize(Roles = "ADMIN,OPERATOR")]
    public async Task<IActionResult> List(
        [FromQuery] Guid? userId,
        [FromQuery] Guid? chargerId,
        [FromQuery] SessionState? state,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default
    )
    {
        var res = await _sessions.ListAsync(userId, chargerId, state, from, to, page, pageSize, ct);
        return Ok(ApiResponse.Ok(res));

    }

    [HttpGet("summary")]
    [Authorize(Roles = "ADMIN,OPERATOR")]
    public async Task<IActionResult> GetSummary(CancellationToken ct)
    {
        var res = await _sessions.GetStateSummaryAsync(ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,OPERATOR,USER")]
    public async Task<IActionResult> Create([FromBody] CreateSessionRequest req, CancellationToken ct)
    {
        var res = await _sessions.CreateAsync(req, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "ADMIN,OPERATOR,USER")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _sessions.GetByIdAsync(id, ct);
        if (res == null) return NotFound(ApiResponse.Fail("Session không tồn tại.", "NOT_FOUND"));
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("{id:guid}/pricing")]
    [Authorize(Roles = "ADMIN,OPERATOR,USER")]
    public async Task<IActionResult> GetPricing(Guid id, CancellationToken ct)
    {
        var res = await _sessions.GetPricingAsync(id, ct);
        if (res == null) return NotFound(ApiResponse.Fail("Session không tồn tại.", "NOT_FOUND"));
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPost("{id:guid}/start")]
    [Authorize(Roles = "ADMIN,OPERATOR,USER")]
    public async Task<IActionResult> Start(Guid id, CancellationToken ct)
    {
        var cmd = await _commands.QueueAsync(id, CommandType.START, ct);
        return Ok(ApiResponse.Ok(cmd));
    }

    [HttpPost("{id:guid}/pause")]
    [Authorize(Roles = "ADMIN,OPERATOR,USER")]
    public async Task<IActionResult> Pause(Guid id, CancellationToken ct)
    {
        var cmd = await _commands.QueueAsync(id, CommandType.PAUSE, ct);
        return Ok(ApiResponse.Ok(cmd));
    }

    [HttpPost("{id:guid}/resume")]
    [Authorize(Roles = "ADMIN,OPERATOR,USER")]
    public async Task<IActionResult> Resume(Guid id, CancellationToken ct)
    {
        var cmd = await _commands.QueueAsync(id, CommandType.RESUME, ct);
        return Ok(ApiResponse.Ok(cmd));
    }

    [HttpPost("{id:guid}/stop")]
    [Authorize(Roles = "ADMIN,OPERATOR,USER")]
    public async Task<IActionResult> Stop(Guid id, CancellationToken ct)
    {
        var cmd = await _commands.QueueAsync(id, CommandType.STOP, ct);
        return Ok(ApiResponse.Ok(cmd));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try
        {
            await _sessions.DeleteAsync(id, ct);
            return Ok(ApiResponse.Ok(message: "Phiên sạc đã được xóa thành công"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_ERROR"));
        }
    }
}
