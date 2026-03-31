using Backend.Application.DTOs.Common;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IVnPayService _vnPayService;

    public PaymentsController(IVnPayService vnPayService)
    {
        _vnPayService = vnPayService;
    }

    [HttpGet("vnpay-ipn")]
    public async Task<IActionResult> VnPayIpn(CancellationToken ct)
    {
        // Convert IQueryCollection to IEnumerable<KeyValuePair<string, string>>
        var queryParams = HttpContext.Request.Query
            .Select(q => new KeyValuePair<string, string>(q.Key, q.Value.ToString()))
            .ToList();

        var res = await _vnPayService.ProcessIpnAsync(queryParams, ct);

        // VNPay expects HTTP 200 with JSON payload string properties
        return Ok(new
        {
            RspCode = res.RspCode,
            Message = res.Message
        });
    }

    [HttpGet("vnpay-return")]
    public IActionResult VnPayReturn()
    {
        // This is usually redirecting back to the Frontend URL
        // In this implementation, the frontend returnURL is set in appsettings / vnp_ReturnUrl
        // Wait, VNPay actually redirects the USER to the vnp_ReturnUrl you generated.
        // It does not hit "vnpay-return" unless you configured it so.
        // If vnp_ReturnUrl points to frontend directly, you don't even need this endpoint.
        return Ok(ApiResponse.Ok("Giao dịch hoàn tất. Vui lòng quay lại ứng dụng."));
    }
}
