using System.Security.Claims;
using Backend.Application.DTOs.Common;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/me")]
public class UserPricingController : ControllerBase
{
    private readonly PricingService _pricing;

    public UserPricingController(PricingService pricing)
    {
        _pricing = pricing;
    }

    [HttpGet("chargers/{chargerId:guid}/current-price")]
    public async Task<IActionResult> GetCurrentPrice(Guid chargerId, CancellationToken ct)
    {
        var res = await _pricing.CalculatePriceAsync(chargerId, GetUserId(), DateTimeOffset.UtcNow, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("stations/{stationId:guid}/chargers/prices")]
    public async Task<IActionResult> GetStationChargerPrices(Guid stationId, CancellationToken ct)
    {
        var res = await _pricing.GetStationChargerPricesAsync(stationId, GetUserId(), ct);
        return Ok(ApiResponse.Ok(res));
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
