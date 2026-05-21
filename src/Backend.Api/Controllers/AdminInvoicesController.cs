using System.Security.Claims;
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
    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
