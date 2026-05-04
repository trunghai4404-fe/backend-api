using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IUserDeviceRepository
{
    Task<UserDevice?> FindByTokenAsync(string fcmToken, CancellationToken ct);
    Task<List<UserDevice>> GetByUserIdAsync(Guid userId, CancellationToken ct);
    Task AddAsync(UserDevice userDevice, CancellationToken ct);
    Task DeleteAsync(UserDevice userDevice, CancellationToken ct);
    Task<List<string>> GetAllTokensAsync(CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
