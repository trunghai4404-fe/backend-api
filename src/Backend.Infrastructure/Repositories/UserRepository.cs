using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Bcpg;

namespace Backend.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;
    public UserRepository(AppDbContext db) => _db = db;

    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct) =>
        _db.Users
            .Include(x => x.Roles)
            .Include(x => x.VehicleModel)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<User?> FindByPhoneOrEmailAsync(string phoneOrEmail, CancellationToken ct)
    {
        var key = phoneOrEmail.Trim().ToLower();
        return _db.Users
            .Include(x => x.Roles)
            .FirstOrDefaultAsync(x =>
                (x.Phone != null && x.Phone == key) ||
                (x.Email != null && x.Email == key), ct);

    }

    public Task<bool> PhoneExistsAsync(string phone, CancellationToken ct) =>
        _db.Users.AnyAsync(x => x.Phone == phone, ct);
    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        _db.Users.AnyAsync(x => x.Email == email, ct);

    public Task AddUserAsync(User user, CancellationToken ct) =>
        _db.Users.AddAsync(user, ct).AsTask();
    public Task AddUserRoleAsync(UserRoleMap role, CancellationToken ct) =>
        _db.UserRoles.AddAsync(role, ct).AsTask();
    public async Task<string[]> GetUserRolesAsync(Guid userId, CancellationToken ct)
    {
        var roles = await _db.UserRoles
            .Where(x => x.UserId == userId)
            .Select(x => x.Role.ToString())
            .ToArrayAsync(ct);
        return roles.Length == 0 ? new[] { "USER" } : roles;
    }
    public Task<User?> FindByExternalLoginAsync(string provider, string providerUserId, CancellationToken ct)
    {
        var prov = provider.Trim().ToUpper();
        var provId = providerUserId.Trim();
        return (
            from el in _db.UserExternalLogins
            where el.Provider == prov && el.ProviderUserId == provId
            join u in _db.Users.Include(x => x.Roles) on el.UserId equals u.Id
            select u
        ).FirstOrDefaultAsync(ct);
    }

    public async Task AddExternalLoginAsync(UserExternalLogin externalLogin, CancellationToken ct)
    {
        await _db.UserExternalLogins.AddAsync(externalLogin, ct);
    }

    public Task<bool> HasExternalLoginAsync(Guid userId, string provider, CancellationToken ct)
    {
        var prov = provider.Trim().ToUpper();
        return _db.UserExternalLogins.AnyAsync(x => x.UserId == userId && x.Provider == prov, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
    public Task<bool> EmailExistsForOtherAsync(string email, Guid currentUserId, CancellationToken ct) =>
    _db.Users.AnyAsync(x => x.Email == email && x.Id != currentUserId, ct);

    public Task<bool> PhoneExistsForOtherAsync(string phone, Guid currentUserId, CancellationToken ct) =>
        _db.Users.AnyAsync(x => x.Phone == phone && x.Id != currentUserId, ct);

    public async Task<(IReadOnlyList<User> users, long total)> SearchUsersAsync(
        string? search,
        bool? isActive,
        bool? isVerified,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        if (pageSize > 100) pageSize = 100;

        var q = _db.Users.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(u =>
                (u.Email != null && u.Email.ToLower().Contains(s)) ||
                (u.Phone != null && u.Phone.ToLower().Contains(s)) ||
                (u.FullName != null && u.FullName.ToLower().Contains(s))
            );
        }

        if (isActive.HasValue) q = q.Where(u => u.IsActive == isActive.Value);
        if (isVerified.HasValue) q = q.Where(u => u.IsVerified == isVerified.Value);

        var total = await q.LongCountAsync(ct);

        var users = await q
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(u => u.Roles)
            .Include(u => u.VehicleModel)
            .ToListAsync(ct);

        return (users, total);
    }
    public async Task SetUserActiveAsync(Guid userId, bool isActive, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(x => x.Id == userId, ct);
        if (user is null) throw new InvalidOperationException("User không tồn tại.");
        user.IsActive = isActive;

    }
    public async Task ReplaceUserRolesAsync(Guid userId, string[] roles, CancellationToken ct)
    {
        var existing = await _db.UserRoles.Where(x => x.UserId == userId).ToListAsync(ct);
        _db.UserRoles.RemoveRange(existing);

        var distinct = roles.Select(r => r.Trim()).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct();

        foreach (var r in distinct)
        {
            if (!Enum.TryParse<UserRole>(r, ignoreCase: true, out var roleEnum))
                throw new InvalidOperationException($"Role không hợp lệ: {r}");

            await _db.UserRoles.AddAsync(new UserRoleMap
            {
                UserId = userId,
                Role = roleEnum,
                CreatedAt = DateTimeOffset.UtcNow
            }, ct);
        }
    }
}
