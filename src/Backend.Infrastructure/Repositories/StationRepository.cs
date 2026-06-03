using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class StationRepository : IStationRepository
{
    private readonly AppDbContext _db;

    public StationRepository(AppDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Station> stations, long total)> SearchAsync(
        string? search,
        StationStatus? status,
        bool onlyAvailable,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        if (pageSize > 100) pageSize = 100;

        var q = _db.Stations.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            var searchPattern = $"%{s}%";
            q = q.Where(x =>
                EF.Functions.ILike(EF.Functions.Unaccent(x.Name), EF.Functions.Unaccent(searchPattern)) ||
                EF.Functions.ILike(EF.Functions.Unaccent(x.Address), EF.Functions.Unaccent(searchPattern)));
        }

        if (status.HasValue)
        {
            q = q.Where(x => x.Status == status.Value);
        }

        if (onlyAvailable)
        {
            q = q.Where(x => x.Chargers.Any(c => c.Status == ChargerStatus.AVAILABLE));
        }

        var total = await q.LongCountAsync(ct);

        var stations = await q
           .Include(x => x.Chargers)
           .OrderByDescending(x => x.CreatedAt)
           .Skip((page - 1) * pageSize)
           .Take(pageSize)
           .ToListAsync(ct);

        return (stations, total);
    }

    public Task<Station?> FindByIdAsync(Guid id, CancellationToken ct) =>
        _db.Stations
            .Include(x => x.Chargers)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct)
    {
        return await _db.Stations
            .AsNoTracking()
            .AnyAsync(x => x.Id == id, ct);
    }

    public Task AddAsync(Station station, CancellationToken ct) =>
        _db.Stations.AddAsync(station, ct).AsTask();

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);

    public async Task<IReadOnlyList<Station>> FindAllWithCoordinatesAsync(CancellationToken ct)
    {
        return await _db.Stations
            .AsNoTracking()
            .Include(x => x.Chargers)
            .Where(s => s.Status == StationStatus.ACTIVE
                     && s.Lat != null
                     && s.Lng != null)
            .ToListAsync(ct);
    }
}

