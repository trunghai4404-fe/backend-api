using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IChargerHeartbeatRepository
{
    Task AddAsync(ChargerHeartbeat hb, CancellationToken ct);
    Task<(IReadOnlyList<ChargerHeartbeat> items, long total)> GetByChargerAsync(
        Guid chargerId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task SaveChangesAsync(CancellationToken ct);
}