using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class ChargerHeartBeatRepository : IChargerHeartbeatRepository
{
    private readonly AppDbContext _db;
    public ChargerHeartBeatRepository(AppDbContext db) => _db = db;

    public Task AddAsync(ChargerHeartbeat hb, CancellationToken ct)
        => _db.ChargerHeartbeats.AddAsync(hb, ct).AsTask();

    public Task SaveChangesAsync(CancellationToken ct)
        => _db.SaveChangesAsync(ct);

    public async Task<(IReadOnlyList<ChargerHeartbeat> items, long total)> GetByChargerAsync(
        Guid chargerId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        page = page <= 0 ? 1 : page;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = _db.ChargerHeartbeats
            .Where(x => x.ChargerId == chargerId)
            .AsQueryable();

        if (from.HasValue) q = q.Where(h => h.Ts >= from.Value.UtcDateTime);
        if (to.HasValue) q = q.Where(h => h.Ts <= to.Value.UtcDateTime);

        var total = await q.LongCountAsync(ct);
        var items = await q.OrderByDescending(h => h.Ts)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(ct);

        return (items, total);
    }
}