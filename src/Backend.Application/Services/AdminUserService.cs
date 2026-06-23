using Backend.Application.DTOs.Admin;
using Backend.Application.DTOs.Vehicles;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;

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
            u.AvatarUrl,
            u.IsVerified,
            u.IsActive,
            u.LastLoginAt,
            u.Roles.Select(r => r.Role.ToString()).ToArray(),
            MapVehicleModel(u.VehicleModel)
        )).ToList();

        return new PagedResult<AdminUserListItem>(page <= 0 ? 1 : page, pageSize <= 0 ? 20 : Math.Min(pageSize, 100), total, items);
    }

    public async Task<AdminUserDetail> GetUserAsync(Guid id, CancellationToken ct)
    {
        var u = await _users.FindByIdAsync(id, ct) ?? throw new InvalidOperationException("User không tồn tại.");
        var roles = await _users.GetUserRolesAsync(u.Id, ct);

        return new AdminUserDetail(
            u.Id, u.Phone, u.Email, u.FullName,
            u.AvatarUrl,
            u.IsVerified, u.IsActive,
            u.LastLoginAt,
            roles,
            MapVehicleModel(u.VehicleModel)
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

    public async Task UpdateRolesAsync(Guid id, Guid actorUserId, UpdateUserRolesRequest req, CancellationToken ct)
    {
        var u = await _users.FindByIdAsync(id, ct) ?? throw new InvalidOperationException("User không tồn tại.");

        if (u.Id == actorUserId)
            throw new UnauthorizedAccessException("Admin không được tự cập nhật quyền của chính mình.");

        if (req.Roles is null || req.Roles.Length == 0)
            throw new InvalidOperationException("Danh sách role không được rỗng.");

        await _users.ReplaceUserRolesAsync(u.Id, req.Roles, ct);
        await _users.SaveChangesAsync(ct);
    }

    private static VehicleModelResponse? MapVehicleModel(VehicleModel? vehicleModel)
    {
        if (vehicleModel is null) return null;

        return new VehicleModelResponse(
            vehicleModel.Id,
            vehicleModel.Brand,
            vehicleModel.ModelName,
            vehicleModel.BatteryCapacityKwh,
            vehicleModel.EnergyConsumptionKwhPerKm,
            vehicleModel.ImageUrl,
            vehicleModel.IsActive
        );
    }
}
