using System.Security.Claims;
using Backend.Application.DTOs.Common;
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
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("me/transactions")]
    public async Task<IActionResult> GetMyTransactions([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var res = await _wallets.GetMyTransactionsSummaryAsync(GetUserId(), page, pageSize, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("me/transactions/{id:guid}")]
    public async Task<IActionResult> GetTransactionDetail(Guid id, CancellationToken ct)
    {
        var res = await _wallets.GetTransactionDetailAsync(GetUserId(), id, ct);
        if (res == null)
        {
            return NotFound(ApiResponse.Fail("Không tìm thấy giao dịch", "TRANSACTION_NOT_FOUND"));
        }
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPost("me/topup")]
    public async Task<IActionResult> Topup([FromBody] TopupRequest req, CancellationToken ct)
    {
        try
        {
            var res = await _wallets.TopupAsync(GetUserId(), req, ct);
            return Ok(ApiResponse.Ok(res, "Nạp tiền thành công"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "INVALID_REQUEST"));
        }
    }

    [HttpPost("me/topup/vnpay")]
    public async Task<IActionResult> TopupVnpay([FromBody] TopupRequest req, CancellationToken ct)
    {
        try
        {
            string ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var res = await _wallets.TopupVnpayAsync(GetUserId(), req, ipAddress, ct);
            return Ok(ApiResponse.Ok(res));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "INVALID_REQUEST"));
        }
    }

    [HttpPost("me/withdraw")]
    public async Task<IActionResult> Withdraw([FromBody] WithdrawRequest req, CancellationToken ct)
    {
        try
        {
            var res = await _wallets.WithdrawAsync(GetUserId(), req, ct);
            return Ok(ApiResponse.Ok(res, "Rút tiền thành công"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "INVALID_REQUEST"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "INSUFFICIENT_BALANCE"));
        }
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
