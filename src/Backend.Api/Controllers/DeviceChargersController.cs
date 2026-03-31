using Backend.Application.DTOs.Command;
using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.Telemetry;
using Backend.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/chargers")]
public class DeviceChargersController : ControllerBase
{
    private readonly TelemetryService _telemetry;
    private readonly CommandService _commands;

    public DeviceChargersController(TelemetryService telemetry, CommandService commands)
    {
        _telemetry = telemetry;
        _commands = commands;
    }

    [HttpPost("{chargerCode}/telemetry")]
    public async Task<IActionResult> Telemetry(string chargerCode, [FromBody] TelemetryIngestRequest req, CancellationToken ct)
    {
        await _telemetry.IngestAsync(chargerCode, req, ct);
        return Ok(ApiResponse.Ok("OK"));
    }

    [HttpPost("{chargerCode}/commands/{commandId:guid}/ack")]
    public async Task<IActionResult> Ack(string chargerCode, Guid commandId, [FromBody] AckCommandRequest req, CancellationToken ct)
    {
        await _commands.AckAsync(chargerCode, commandId, req, ct);
        return Ok(ApiResponse.Ok("OK"));
    }
}