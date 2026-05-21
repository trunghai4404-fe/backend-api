using System.Security.Claims;
using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.Invoice;
using Backend.Application.DTOs.Loyalty;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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
        return Ok(ApiResponse.Ok(res));
    }

    // [HttpGet("{id:guid}")]
    // public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    // {
    //     var res = await _invoices.GetInvoiceByIdAsync(id, ct);
    //     if (res == null) return NotFound(ApiResponse.Fail("Invoice không tồn tại.", "NOT_FOUND"));

    //     var userId = GetUserId();
    //     if (res.User.Id != userId)
    //     {
    //         return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("Bạn không có quyền truy cập hóa đơn này.", "FORBIDDEN"));
    //     }

    //     return Ok(ApiResponse.Ok(res));
    // }

    /// <summary>Lấy chi tiết hóa đơn với toàn bộ thông tin phiên sạc, thanh toán, booking</summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken ct)
    {
        try
        {
            var res = await _invoices.GetInvoiceDetailAsync(id, ct);
            var userId = GetUserId();
            if (res.User.UserId != userId)
            {
                return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail("Bạn không có quyền truy cập hóa đơn này.", "FORBIDDEN"));
            }

            return Ok(ApiResponse.Ok(res));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
    }

    [HttpPost("{id:guid}/pay")]
    public async Task<IActionResult> Pay(Guid id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PayInvoiceRequest? req, CancellationToken ct)
    {
        try
        {
            var userId = GetUserId();
            var res = await _invoices.PayInvoiceAsync(userId, id, req, ct);
            return Ok(ApiResponse.Ok(res, "Thanh toán hóa đơn thành công"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "PAYMENT_ERROR"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message, "FORBIDDEN"));
        }
    }

    [HttpPost("{id:guid}/pay-vnpay")]
    public async Task<IActionResult> PayVnPay(Guid id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] PayInvoiceRequest? req, CancellationToken ct)
    {
        try
        {
            var userId = GetUserId();
            string ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var res = await _invoices.PayInvoiceVnPayAsync(userId, id, req, ipAddress, ct);
            return Ok(ApiResponse.Ok(res));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "VNPAY_ERROR"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message, "FORBIDDEN"));
        }
    }

    [HttpPost("{id:guid}/apply-voucher")]
    public async Task<IActionResult> PreviewVoucher(Guid id, [FromBody] ApplyVoucherRequest req, CancellationToken ct)
    {
        try
        {
            var res = await _invoices.PreviewVoucherAsync(GetUserId(), id, req, ct);
            return Ok(ApiResponse.Ok(res));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "VOUCHER_ERROR"));
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(ex.Message, "FORBIDDEN"));
        }
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
