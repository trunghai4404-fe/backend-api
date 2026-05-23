using System.ComponentModel.DataAnnotations;
using Backend.Application.DTOs.Vehicles;

namespace Backend.Application.DTOs.Admin;

public record AdminUserListItem(
    Guid Id,
    string? Phone,
    string? Email,
    string? FullName,
    string? AvatarUrl,
    bool IsVerified,
    bool IsActive,
    DateTimeOffset? LastLoginAt,
    string[] Roles,
    VehicleModelResponse? VehicleModel
);
public record AdminUserDetail(
    Guid Id,
    string? Phone,
    string? Email,
    string? FullName,
    string? AvatarUrl,
    bool IsVerified,
    bool IsActive,
    DateTimeOffset? LastLoginAt,
    string[] Roles,
    VehicleModelResponse? VehicleModel
);
public record PagedResult<T>(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<T> Items
);
public record UpdateUserStatusRequest(bool IsActive);
public record UpdateUserRolesRequest(string[] Roles);
public record UserRolesResponse(Guid UserId, string[] Roles);
