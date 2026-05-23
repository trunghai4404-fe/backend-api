
using Backend.Application.DTOs.Vehicles;

namespace Backend.Application.DTOs.Users;

public record UserMeResponse(
    Guid Id,
    string? Phone,
    string? Email,
    string? FullName,
    string? AvatarUrl,
    bool IsVerified,
    bool IsActive,
    string[] Roles,
    VehicleModelResponse? VehicleModel  // Thông tin đầy đủ của xe đã chọn
);

public record UpdateMyProfileRequest(
    string? FullName,
    string? Email,
    string? Phone
);
