using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class ChargerRepository : IChargerRepository
{
    private readonly AppDbContext _db;

    public ChargerRepository(AppDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Charger> chargers, long total)> SearchAsync(
        string? search,
        ChargerStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        if (pageSize > 100) pageSize = 100;

        var q = _db.Chargers.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(x =>
                (x.DisplayName != null && x.DisplayName.ToLower().Contains(s)) ||
                x.ChargerCode.ToLower().Contains(s));
        }

        if (status.HasValue)
        {
            q = q.Where(x => x.Status == status.Value);
        }

        var total = await q.LongCountAsync(ct);

        var chargers = await q
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(ct);

        return (chargers, total);
    }
    public async Task<(IReadOnlyList<Charger> chargers, long total)> GetByStationAsync(
        Guid stationId,
        ChargerStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        if (pageSize > 100) pageSize = 100;

        var q = _db.Chargers
            .Where(x => x.StationId == stationId)
            .AsQueryable();

        if (status.HasValue)
        {
            q = q.Where(x => x.Status == status.Value);
        }

        var total = await q.LongCountAsync(ct);

        var chargers = await q
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(ct);

        return (chargers, total);
    }

    public Task<Charger?> FindByIdAsync(Guid id, CancellationToken ct) =>
        _db.Chargers.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<Charger?> FindByCodeAsync(string chargerCode, CancellationToken ct) =>
        _db.Chargers.FirstOrDefaultAsync(x => x.ChargerCode == chargerCode, ct);

    public async Task<bool> ExistsByCodeAsync(string chargerCode, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(chargerCode))
            return false;
        return await _db.Chargers
            .AsNoTracking()
            .AnyAsync(x => EF.Functions.ILike(x.ChargerCode, chargerCode), ct);
    }

    public Task AddAsync(Charger charger, CancellationToken ct) =>
        _db.Chargers.AddAsync(charger, ct).AsTask();

    public Task SaveChangesAsync(CancellationToken ct) =>
        _db.SaveChangesAsync(ct);

}