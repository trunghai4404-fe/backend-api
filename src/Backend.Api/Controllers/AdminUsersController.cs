using Backend.Application.DTOs.Admin;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/admin/users")]
[Authorize(Roles = "ADMIN")]
public class AdminUsersController : ControllerBase
{
    private readonly AdminUserService _admin;

    public AdminUsersController(AdminUserService admin) => _admin = admin;

    // GET /api/v1/admin/users?search=&page=&pageSize=&isActive=&isVerified=
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] bool? isVerified,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var res = await _admin.ListUsersAsync(search, isActive, isVerified, page, pageSize, ct);
        return Ok(new { success = true, data = res });
    }

    // GET /api/v1/admin/users/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var res = await _admin.GetUserAsync(id, ct);
        return Ok(new { success = true, data = res });
    }

    // PUT /api/v1/admin/users/{id}/status
    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateUserStatusRequest req, CancellationToken ct)
    {
        await _admin.UpdateStatusAsync(id, req, ct);
        return Ok(new { success = true, message = "Cập nhật trạng thái user thành công." });
    }

    // GET /api/v1/admin/users/{id}/roles
    [HttpGet("{id:guid}/roles")]
    public async Task<IActionResult> GetRoles(Guid id, CancellationToken ct)
    {
        var res = await _admin.GetRolesAsync(id, ct);
        return Ok(new { success = true, data = res });
    }

    // PUT /api/v1/admin/users/{id}/roles
    [HttpPut("{id:guid}/roles")]
    public async Task<IActionResult> UpdateRoles(Guid id, UpdateUserRolesRequest req, CancellationToken ct)
    {
        await _admin.UpdateRolesAsync(id, req, ct);
        return Ok(new { success = true, message = "Cập nhật role thành công." });
    }
}
