namespace Backend.Application.DTOs.Users;

public record UserMeResponse(
    Guid Id,
    string? Phone,
    string? Email,
    string? FullName,
    bool IsVerified,
    bool IsActive,
    string[] Roles,
    Guid? VehicleModelId,
    string? VehicleModelName   // "<Brand> <ModelName>" hoặc null nếu chưa chọn
);

public record UpdateMyProfileRequest(
    string? FullName,
    string? Email,
    string? Phone
);
