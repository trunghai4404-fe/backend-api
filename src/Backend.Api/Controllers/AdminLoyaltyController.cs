using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.Loyalty;
using Backend.Application.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Backend.Api.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN,OPERATOR")]
public class AdminLoyaltyController : ControllerBase
{
    private readonly LoyaltyService _loyalty;

    public AdminLoyaltyController(LoyaltyService loyalty)
    {
        _loyalty = loyalty;
    }

    [HttpGet("api/v1/admin/membership-tiers")]
    public async Task<IActionResult> ListTiers([FromQuery] bool? isActive, CancellationToken ct)
        => Ok(ApiResponse.Ok(await _loyalty.GetMembershipTiersAsync(isActive, ct)));

    [HttpGet("api/v1/admin/membership-tiers/{id:guid}")]
    public async Task<IActionResult> GetTier(Guid id, CancellationToken ct)
    {
        var res = await _loyalty.GetMembershipTierAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Hang thanh vien khong ton tai.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/membership-tiers")]
    public async Task<IActionResult> CreateTier([FromBody] UpsertMembershipTierRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.CreateMembershipTierAsync(req, ct), "Tao hang thanh vien thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpPut("api/v1/admin/membership-tiers/{id:guid}")]
    public async Task<IActionResult> UpdateTier(Guid id, [FromBody] UpsertMembershipTierRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.UpdateMembershipTierAsync(id, req, ct), "Cap nhat hang thanh vien thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpDelete("api/v1/admin/membership-tiers/{id:guid}")]
    public async Task<IActionResult> DeleteTier(Guid id, CancellationToken ct)
    {
        try { await _loyalty.DeleteMembershipTierAsync(id, ct); return Ok(ApiResponse.Ok("Xoa hang thanh vien thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_ERROR")); }
    }

    [HttpGet("api/v1/admin/user-memberships")]
    public async Task<IActionResult> ListMemberships([FromQuery] Guid? userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchMembershipsAsync(userId, page, pageSize, ct)));

    [HttpPost("api/v1/admin/user-memberships")]
    public async Task<IActionResult> CreateMembership([FromBody] UpsertUserMembershipRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.UpsertUserMembershipAsync(null, req, ct), "Tao membership user thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpPut("api/v1/admin/user-memberships/{id:guid}")]
    public async Task<IActionResult> UpdateMembership(Guid id, [FromBody] UpsertUserMembershipRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.UpsertUserMembershipAsync(id, req, ct), "Cap nhat membership user thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpDelete("api/v1/admin/user-memberships/{id:guid}")]
    public async Task<IActionResult> DeleteMembership(Guid id, CancellationToken ct)
    {
        try { await _loyalty.DeleteUserMembershipAsync(id, ct); return Ok(ApiResponse.Ok("Xoa membership user thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_ERROR")); }
    }

    [HttpPost("api/v1/admin/points/adjust")]
    public async Task<IActionResult> AdjustPoints([FromBody] AdjustPointsRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.AdjustPointsAsync(req, ct), "Dieu chinh diem thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "POINT_ERROR")); }
    }

    [HttpGet("api/v1/admin/point-transactions")]
    public async Task<IActionResult> ListPointTransactions(
        [FromQuery] Guid? userId,
        [FromQuery] PointTransactionType? type,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchPointTransactionsAsync(userId, type, page, pageSize, ct)));

    [HttpGet("api/v1/admin/voucher-templates")]
    public async Task<IActionResult> ListVoucherTemplates([FromQuery] bool? isActive, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchVoucherTemplatesAsync(isActive, page, pageSize, ct)));

    [HttpGet("api/v1/admin/voucher-templates/{id:guid}")]
    public async Task<IActionResult> GetVoucherTemplate(Guid id, CancellationToken ct)
    {
        var res = await _loyalty.GetVoucherTemplateAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Template voucher khong ton tai.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/voucher-templates")]
    public async Task<IActionResult> CreateVoucherTemplate([FromBody] UpsertVoucherTemplateRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.CreateVoucherTemplateAsync(req, ct), "Tao template voucher thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpPut("api/v1/admin/voucher-templates/{id:guid}")]
    public async Task<IActionResult> UpdateVoucherTemplate(Guid id, [FromBody] UpsertVoucherTemplateRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.UpdateVoucherTemplateAsync(id, req, ct), "Cap nhat template voucher thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpDelete("api/v1/admin/voucher-templates/{id:guid}")]
    public async Task<IActionResult> DeleteVoucherTemplate(Guid id, CancellationToken ct)
    {
        try { await _loyalty.DeleteVoucherTemplateAsync(id, ct); return Ok(ApiResponse.Ok("Xoa template voucher thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_ERROR")); }
    }

    [HttpGet("api/v1/admin/user-vouchers")]
    public async Task<IActionResult> ListUserVouchers(
        [FromQuery] Guid? userId,
        [FromQuery] UserVoucherStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchUserVouchersAsync(userId, status, page, pageSize, ct)));

    [HttpGet("api/v1/admin/user-vouchers/{id:guid}")]
    public async Task<IActionResult> GetUserVoucher(Guid id, CancellationToken ct)
    {
        var res = await _loyalty.GetUserVoucherAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Voucher user khong ton tai.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/user-vouchers")]
    public async Task<IActionResult> CreateUserVoucher([FromBody] AdminIssueUserVoucherRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.AdminIssueUserVouchersAsync(req, GetUserIdOrNull(), ct), "Phat voucher thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpPut("api/v1/admin/user-vouchers/{id:guid}")]
    public async Task<IActionResult> UpdateUserVoucher(Guid id, [FromBody] AdminUpsertUserVoucherRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.AdminUpdateUserVoucherAsync(id, req, ct), "Cap nhat voucher user thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpDelete("api/v1/admin/user-vouchers/{id:guid}")]
    public async Task<IActionResult> DeleteUserVoucher(Guid id, CancellationToken ct)
    {
        try { await _loyalty.DeleteUserVoucherAsync(id, ct); return Ok(ApiResponse.Ok("Xoa voucher user thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_ERROR")); }
    }

    [HttpGet("api/v1/admin/voucher-exchange-options")]
    public async Task<IActionResult> ListExchangeOptions([FromQuery] bool? isActive, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchExchangeOptionsAsync(isActive, page, pageSize, ct)));

    [HttpGet("api/v1/admin/voucher-exchange-options/{id:guid}")]
    public async Task<IActionResult> GetExchangeOption(Guid id, CancellationToken ct)
    {
        var res = await _loyalty.GetExchangeOptionAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Goi doi voucher khong ton tai.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/voucher-exchange-options")]
    public async Task<IActionResult> CreateExchangeOption([FromBody] UpsertVoucherExchangeOptionRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.CreateExchangeOptionAsync(req, ct), "Tao goi doi voucher thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpPut("api/v1/admin/voucher-exchange-options/{id:guid}")]
    public async Task<IActionResult> UpdateExchangeOption(Guid id, [FromBody] UpsertVoucherExchangeOptionRequest req, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.UpdateExchangeOptionAsync(id, req, ct), "Cap nhat goi doi voucher thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR")); }
    }

    [HttpDelete("api/v1/admin/voucher-exchange-options/{id:guid}")]
    public async Task<IActionResult> DeleteExchangeOption(Guid id, CancellationToken ct)
    {
        try { await _loyalty.DeleteExchangeOptionAsync(id, ct); return Ok(ApiResponse.Ok("Xoa goi doi voucher thanh cong")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_ERROR")); }
    }

    [HttpGet("api/v1/admin/voucher-redemptions")]
    public async Task<IActionResult> ListRedemptions([FromQuery] Guid? userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchVoucherRedemptionsAsync(userId, page, pageSize, ct)));

    [HttpGet("api/v1/admin/voucher-campaigns")]
    public async Task<IActionResult> ListCampaigns(
        [FromQuery] VoucherCampaignStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(ApiResponse.Ok(await _loyalty.SearchVoucherCampaignsAsync(status, page, pageSize, ct)));

    [HttpGet("api/v1/admin/voucher-campaigns/{id:guid}")]
    public async Task<IActionResult> GetCampaign(Guid id, CancellationToken ct)
    {
        var res = await _loyalty.GetVoucherCampaignAsync(id, ct);
        return res == null ? NotFound(ApiResponse.Fail("Chien dich voucher khong ton tai.", "NOT_FOUND")) : Ok(ApiResponse.Ok(res));
    }

    [HttpPost("api/v1/admin/voucher-campaigns/{id:guid}/cancel")]
    public async Task<IActionResult> CancelCampaign(Guid id, CancellationToken ct)
    {
        try { return Ok(ApiResponse.Ok(await _loyalty.CancelVoucherCampaignAsync(id, ct), "Da huy chien dich voucher")); }
        catch (InvalidOperationException ex) { return BadRequest(ApiResponse.Fail(ex.Message, "CAMPAIGN_ERROR")); }
    }

    private Guid? GetUserIdOrNull()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var userId) ? userId : null;
    }
}
