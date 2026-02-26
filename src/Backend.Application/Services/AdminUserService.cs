using Backend.Application.DTOs.Admin;
using Backend.Application.Interfaces;

namespace Backend.Application.Services;

public class AdminUserService
{
    private readonly IUserRepository _users;

    public AdminUserService(IUserRepository users) => _users = users;

    public async Task<PagedResult<AdminUserListItem>> ListUsersAsync(
        string? search,
        bool? isActive,
        bool? isVerified,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (users, total) = await _users.SearchUsersAsync(search, isActive, isVerified, page, pageSize, ct);

        var items = users.Select(u => new AdminUserListItem(
            u.Id,
            u.Phone,
            u.Email,
            u.FullName,
            u.IsVerified,
            u.IsActive,
            u.CreatedAt,
            u.LastLoginAt,
            u.Roles.Select(r => r.Role.ToString()).ToArray()
        )).ToList();

        return new PagedResult<AdminUserListItem>(page <= 0 ? 1 : page, pageSize <= 0 ? 20 : Math.Min(pageSize, 100), total, items);
    }

    public async Task<AdminUserDetail> GetUserAsync(Guid id, CancellationToken ct)
    {
        var u = await _users.FindByIdAsync(id, ct) ?? throw new InvalidOperationException("User không tồn tại.");
        var roles = await _users.GetUserRolesAsync(u.Id, ct);

        return new AdminUserDetail(
            u.Id, u.Phone, u.Email, u.FullName,
            u.IsVerified, u.IsActive,
            u.CreatedAt, u.UpdatedAt, u.LastLoginAt,
            roles
        );
    }

    public async Task UpdateStatusAsync(Guid id, UpdateUserStatusRequest req, CancellationToken ct)
    {
        await _users.SetUserActiveAsync(id, req.IsActive, ct);
        await _users.SaveChangesAsync(ct);
    }

    public async Task<UserRolesResponse> GetRolesAsync(Guid id, CancellationToken ct)
    {
        var u = await _users.FindByIdAsync(id, ct) ?? throw new InvalidOperationException("User không tồn tại.");
        var roles = await _users.GetUserRolesAsync(u.Id, ct);
        return new UserRolesResponse(u.Id, roles);
    }

    public async Task UpdateRolesAsync(Guid id, UpdateUserRolesRequest req, CancellationToken ct)
    {
        var u = await _users.FindByIdAsync(id, ct) ?? throw new InvalidOperationException("User không tồn tại.");

        if (req.Roles is null || req.Roles.Length == 0)
            throw new InvalidOperationException("Danh sách role không được rỗng.");

        await _users.ReplaceUserRolesAsync(u.Id, req.Roles, ct);
        await _users.SaveChangesAsync(ct);
    }
}
