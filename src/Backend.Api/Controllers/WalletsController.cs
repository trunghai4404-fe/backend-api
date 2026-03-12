using System.Security.Claims;
using Backend.Application.DTOs.Wallets;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/wallets")]
[Authorize]
public class WalletsController : ControllerBase
{
    private readonly WalletService _wallets;

    public WalletsController(WalletService wallets)
    {
        _wallets = wallets;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyWallet(CancellationToken ct)
    {
        var res = await _wallets.GetMyWalletAsync(GetUserId(), ct);
        return Ok(new { success = true, data = res });
    }

    [HttpGet("me/transactions")]
    public async Task<IActionResult> GetMyTransactions([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var res = await _wallets.GetMyTransactionsAsync(GetUserId(), page, pageSize, ct);
        return Ok(new { success = true, data = res });
    }

    [HttpPost("me/topup")]
    public async Task<IActionResult> Topup([FromBody] TopupRequest req, CancellationToken ct)
    {
        try
        {
            var res = await _wallets.TopupAsync(GetUserId(), req, ct);
            return Ok(new { success = true, data = res, message = "Nạp tiền thành công" });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost("me/topup/vnpay")]
    public async Task<IActionResult> TopupVnpay([FromBody] TopupRequest req, CancellationToken ct)
    {
        try
        {
            string ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var res = await _wallets.TopupVnpayAsync(GetUserId(), req, ipAddress, ct);
            return Ok(new { success = true, data = res });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
