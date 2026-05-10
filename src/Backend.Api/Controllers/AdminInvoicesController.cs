using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.Invoice;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/admin/invoices")]
[Authorize(Roles = "ADMIN,OPERATOR")]
public class AdminInvoicesController : ControllerBase
{
    private readonly InvoiceService _invoices;

    public AdminInvoicesController(InvoiceService invoices)
    {
        _invoices = invoices;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] Guid? userId,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var res = await _invoices.SearchInvoicesAsync(userId, status, from, to, page, pageSize, ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _invoices.GetInvoiceByIdAsync(id, ct);
        if (res == null) return NotFound(ApiResponse.Fail("Invoice không tồn tại.", "NOT_FOUND"));
        return Ok(ApiResponse.Ok(res));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try
        {
            await _invoices.DeleteAsync(id, ct);
            return Ok(ApiResponse.Ok(message: "Hóa đơn đã được xóa thành công"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_ERROR"));
        }
    }
}
