using System.Security.Claims;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/invoices")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly InvoiceService _invoices;

    public InvoicesController(InvoiceService invoices)
    {
        _invoices = invoices;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var userId = GetUserId();
        var res = await _invoices.SearchInvoicesAsync(userId, status, from, to, page, pageSize, ct);
        return Ok(new { success = true, data = res });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _invoices.GetInvoiceByIdAsync(id, ct);
        if (res == null) return NotFound(new { success = false, message = "Invoice không tồn tại." });

        var userId = GetUserId();
        if (res.UserId != userId)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = "Bạn không có quyền truy cập hóa đơn này." });
        }

        return Ok(new { success = true, data = res });
    }

    [HttpPost("{id:guid}/pay")]
    public async Task<IActionResult> Pay(Guid id, CancellationToken ct)
    {
        try
        {
            var userId = GetUserId();
            var res = await _invoices.PayInvoiceAsync(userId, id, ct);
            return Ok(new { success = true, data = res, message = "Thanh toán hóa đơn thành công" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/pay-vnpay")]
    public async Task<IActionResult> PayVnPay(Guid id, CancellationToken ct)
    {
        try
        {
            var userId = GetUserId();
            string ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var res = await _invoices.PayInvoiceVnPayAsync(userId, id, ipAddress, ct);
            return Ok(new { success = true, data = res });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = ex.Message });
        }
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
