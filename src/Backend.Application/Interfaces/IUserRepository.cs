using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<User?> FindByPhoneOrEmailAsync(string phoneOrEmail, CancellationToken ct);

    Task<bool> PhoneExistsAsync(string phone, CancellationToken ct);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct);

    Task AddUserAsync(User user, CancellationToken ct);
    Task AddUserRoleAsync(UserRoleMap role, CancellationToken ct);
    Task<string[]> GetUserRolesAsync(Guid userId, CancellationToken ct);

    Task<bool> EmailExistsForOtherAsync(string email, Guid currentUserId, CancellationToken ct);
    Task<bool> PhoneExistsForOtherAsync(string phone, Guid currentUserId, CancellationToken ct);
    Task<User?> FindByExternalLoginAsync(string provider, string providerUserId, CancellationToken ct);
    Task AddExternalLoginAsync(UserExternalLogin externalLogin, CancellationToken ct);
    Task<bool> HasExternalLoginAsync(Guid userId, string provider, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);

    //Admin list
    Task<(IReadOnlyList<User> users, long total)> SearchUsersAsync(
        string? search,
        bool? isActive,
        bool? isVerified,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task SetUserActiveAsync(Guid userId, bool isActive, CancellationToken ct);
    Task ReplaceUserRolesAsync(Guid userId, string[] roles, CancellationToken ct);
}