namespace Backend.Application.DTOs.Users;

public record UserMeResponse(
    Guid Id,
    string? Phone,
    string? Email,
    string? FullName,
    bool IsVerified,
    bool IsActive,
    string[] Roles
);

public record UpdateMyProfileRequest(
    string? FullName,
    string? Email,
    string? Phone
);
