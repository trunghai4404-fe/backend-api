using Backend.Application.DTOs.Users;
using Backend.Application.DTOs.Vehicles;
using Backend.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Backend.Application.Services;

public class UserService
{
    private readonly IUserRepository _users;
    private readonly AuthService _auth;
    private readonly ImageStorageService _images;

    public UserService(IUserRepository users, AuthService auth, ImageStorageService images)
    {
        _users = users;
        _auth = auth;
        _images = images;
    }

    public async Task<UserMeResponse> GetMeAsync(Guid userId, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        var roles = await _users.GetUserRolesAsync(user.Id, ct);

        VehicleModelResponse? vehicleModel = null;
        if (user.VehicleModel != null)
        {
            vehicleModel = new VehicleModelResponse(
                user.VehicleModel.Id,
                user.VehicleModel.Brand,
                user.VehicleModel.ModelName,
                user.VehicleModel.BatteryCapacityKwh,
                user.VehicleModel.EnergyConsumptionKwhPerKm,
                user.VehicleModel.ImageUrl,
                user.VehicleModel.IsActive
            );
        }

        return new UserMeResponse(
            user.Id,
            user.Phone,
            user.Email,
            user.FullName,
            user.AvatarUrl,
            user.IsVerified,
            user.IsActive,
            roles,
            vehicleModel
        );
    }

    public async Task UpdateMeAsync(Guid userId, UpdateMyProfileRequest req, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        if (req.FullName is not null)
            user.FullName = req.FullName.Trim();

        if (req.Email is not null)
        {
            var newEmail = req.Email.Trim();

            if (await _users.EmailExistsForOtherAsync(newEmail, userId, ct))
                throw new InvalidOperationException("Email đã được sử dụng.");

            if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            {
                user.PendingEmail = newEmail;
                user.IsVerified = false;

                // ✅ GỌI AUTH SERVICE
                await _auth.RequestEmailChangeOtpAsync(user, ct);
            }
        }
        if (req.Phone is not null)
        {
            var newPhone = req.Phone.Trim();

            if (await _users.PhoneExistsForOtherAsync(newPhone, userId, ct))
                throw new InvalidOperationException("Số điện thoại đã được sử dụng.");

            if (!string.Equals(user.Phone, newPhone, StringComparison.OrdinalIgnoreCase))
            {
                user.PendingPhone = newPhone;
                user.IsVerified = false;

                // ✅ GỌI AUTH SERVICE
                await _auth.RequestPhoneChangeOtpAsync(user, ct);
            }
        }

        await _users.SaveChangesAsync(ct);
    }

    public async Task<UserMeResponse> UploadMyAvatarAsync(Guid userId, IFormFile file, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        var oldAvatarUrl = user.AvatarUrl;
        var avatarUrl = await _images.UploadImageAsync(file, "users/avatars", $"user-avatar-{userId}", ct);

        user.AvatarUrl = avatarUrl;
        await _users.SaveChangesAsync(ct);
        await _images.DeleteImageByUrlAsync(oldAvatarUrl, ct);

        return await GetMeAsync(userId, ct);
    }

    public async Task<UserMeResponse> RemoveMyAvatarAsync(Guid userId, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("User không tồn tại.");

        var oldAvatarUrl = user.AvatarUrl;
        user.AvatarUrl = null;
        await _users.SaveChangesAsync(ct);
        await _images.DeleteImageByUrlAsync(oldAvatarUrl, ct);

        return await GetMeAsync(userId, ct);
    }
}
