using System.Security.Claims;
using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.Loyalty;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/loyalty")]
[Authorize]
public class LoyaltyController : ControllerBase
{
    private readonly LoyaltyService _loyalty;

    public LoyaltyController(LoyaltyService loyalty)
    {
        _loyalty = loyalty;
    }

    [HttpGet("membership")]
    public async Task<IActionResult> GetMyMembership(CancellationToken ct)
        => Ok(ApiResponse.Ok(await _loyalty.GetOrCreateMembershipDtoAsync(GetUserId(), ct)));

    [HttpGet("point-transactions")]
    public async Task<IActionResult> GetMyPointTransactions(
        [FromQuery] PointTransactionType? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchPointTransactionsAsync(GetUserId(), type, page, pageSize, ct)));

    [HttpGet("vouchers")]
    public async Task<IActionResult> GetMyVouchers(
        [FromQuery] UserVoucherStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.GetMyVouchersAsync(GetUserId(), status, page, pageSize, ct)));

    [HttpGet("voucher-exchange-options")]
    public async Task<IActionResult> GetExchangeOptions([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchExchangeOptionsAsync(true, page, pageSize, ct)));

    [HttpPost("redeem-voucher")]
    public async Task<IActionResult> RedeemVoucher([FromBody] RedeemVoucherRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.RedeemVoucherAsync(GetUserId(), req, ct), "Doi voucher thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "REDEEM_ERROR")); }
    }

    [HttpGet("voucher-redemptions")]
    public async Task<IActionResult> GetMyRedemptions([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchVoucherRedemptionsAsync(GetUserId(), page, pageSize, ct)));

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
