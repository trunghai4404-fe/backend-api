using System.ComponentModel.DataAnnotations;

namespace Backend.Application.DTOs.Admin;

public record AdminUserListItem(
    Guid Id,
    string? Phone,
    string? Email,
    string? FullName,
    bool IsVerified,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt,
    string[] Roles
);
public record AdminUserDetail(
    Guid Id,
    string? Phone,
    string? Email,
    string? FullName,
    bool IsVerified,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdateAt,
    DateTimeOffset? LastLoginAt,
    string[] Roles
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