namespace Backend.Application.DTOs.Users;

public record UserDeviceDto(
    string FcmToken,
    string? DeviceName,
    string? DeviceOs,
    DateTimeOffset LastUsedAt
);
