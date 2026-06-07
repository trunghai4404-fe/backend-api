using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;

namespace Backend.Infrastructure.Repositories;

public class UserNotificationPreferenceRepository : IUserNotificationPreferenceRepository
{
    private readonly AppDbContext _db;

    public UserNotificationPreferenceRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<UserNotificationPreference?> FindByUserIdAsync(Guid userId, CancellationToken ct)
    {
        return _db.UserNotificationPreferences.FirstOrDefaultAsync(x => x.UserId == userId, ct);
    }

    public async Task AddAsync(UserNotificationPreference preference, CancellationToken ct)
    {
        await _db.UserNotificationPreferences.AddAsync(preference, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
