using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class UserDeviceRepository : IUserDeviceRepository
{
    private readonly AppDbContext _dbContext;

    public UserDeviceRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<UserDevice?> FindByTokenAsync(string fcmToken, CancellationToken ct)
    {
        return _dbContext.UserDevices.FirstOrDefaultAsync(x => x.FcmToken == fcmToken, ct);
    }

    public Task<List<UserDevice>> GetByUserIdAsync(Guid userId, CancellationToken ct)
    {
        return _dbContext.UserDevices.Where(x => x.UserId == userId).ToListAsync(ct);
    }

    public async Task AddAsync(UserDevice userDevice, CancellationToken ct)
    {
        await _dbContext.UserDevices.AddAsync(userDevice, ct);
    }

    public Task DeleteAsync(UserDevice userDevice, CancellationToken ct)
    {
        _dbContext.UserDevices.Remove(userDevice);
        return Task.CompletedTask;
    }

    public Task<List<string>> GetAllTokensAsync(CancellationToken ct)
    {
        return _dbContext.UserDevices.Select(x => x.FcmToken).Distinct().ToListAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _dbContext.SaveChangesAsync(ct);
    }
}
