using Backend.Application.DTOs.Chargers;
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
        Guid? stationId,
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

        if (stationId.HasValue)
        {
            q = q.Where(x => x.StationId == stationId.Value);
        }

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

    public async Task<IReadOnlyList<ChargerStatusSummaryItem>> GetStatusSummaryAsync(CancellationToken ct)
    {
        return await _db.Chargers
            .GroupBy(x => x.Status)
            .Select(g => new ChargerStatusSummaryItem(g.Key, g.LongCount()))
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public Task<Charger?> FindByIdAsync(Guid id, CancellationToken ct) =>
        _db.Chargers.Include(c => c.Station).FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<Charger?> FindByCodeAsync(string chargerCode, CancellationToken ct) =>
        _db.Chargers.Include(c => c.Station).FirstOrDefaultAsync(x => x.ChargerCode == chargerCode, ct);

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

    public async Task<IReadOnlyList<Charger>> GetAllAvailableWithStationAsync(CancellationToken ct) =>
        await _db.Chargers
            .Include(c => c.Station)
            .Where(c => c.Status == ChargerStatus.AVAILABLE
                     && c.Station.Lat.HasValue
                     && c.Station.Lng.HasValue)
            .AsNoTracking()
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Charger>> GetAllWithStationAsync(CancellationToken ct) =>
        await _db.Chargers
            .Include(c => c.Station)
            .Where(c => c.Station.Lat.HasValue
                     && c.Station.Lng.HasValue)
            .AsNoTracking()
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ChargerMonitoringSnapshot>> GetMonitoringSnapshotAsync(CancellationToken ct)
    {
        // Bước 1: lấy latest telemetry Id per charger (subquery)
        var latestTelemetryIds = _db.ChargingTelemetry
            .GroupBy(t => t.ChargerId)
            .Select(g => g.OrderByDescending(t => t.Ts).First().Id);

        // Bước 2: left-join charger -> active session -> latest telemetry
        var result = await (
            from c in _db.Chargers.Include(c => c.Station)
            join cs in _db.ChargingSessions
                .Where(s => s.State == SessionState.RUNNING || s.State == SessionState.PAUSED)
                on c.Id equals cs.ChargerId into sessionGroup
            from cs in sessionGroup.DefaultIfEmpty()
            join t in _db.ChargingTelemetry
                .Where(t => latestTelemetryIds.Contains(t.Id))
                on c.Id equals t.ChargerId into telemetryGroup
            from t in telemetryGroup.DefaultIfEmpty()
            orderby c.CreatedAt descending
            select new ChargerMonitoringSnapshot
            {
                Id = c.Id,
                StationId = c.StationId,
                StationName = c.Station.Name,
                ChargerCode = c.ChargerCode,
                DisplayName = c.DisplayName,
                Status = c.Status,
                MaxPowerW = c.MaxPowerW,
                PricePerKwh = c.PricePerKwh,
                LastSeenAt = c.LastSeenAt.HasValue
                                    ? new DateTimeOffset(c.LastSeenAt.Value, TimeSpan.Zero)
                                    : (DateTimeOffset?)null,

                // Session
                SessionId = cs == null ? (Guid?)null : cs.Id,
                SessionUserId = cs == null ? (Guid?)null : cs.UserId,
                SessionState = cs == null ? (SessionState?)null : cs.State,
                SessionStartAt = cs == null || cs.StartAt == null
                                    ? (DateTimeOffset?)null
                                    : new DateTimeOffset(cs.StartAt.Value, TimeSpan.Zero),
                SessionEnergyKwh = cs == null ? (decimal?)null : cs.EnergyKwh,
                SessionCost = cs == null ? (decimal?)null : cs.Cost,

                // Telemetry
                TelemetryTs = t == null
                                    ? (DateTimeOffset?)null
                                    : new DateTimeOffset(t.Ts, TimeSpan.Zero),
                TelemetryVoltage = t == null ? (decimal?)null : t.Voltage,
                TelemetryCurrent = t == null ? (decimal?)null : t.Current,
                TelemetryPowerW = t == null ? (decimal?)null : t.PowerW,
                TelemetryTemperatureC = t == null ? (decimal?)null : t.TemperatureC,
            }
        ).AsNoTracking().ToListAsync(ct);

        return result;
    }

    public async Task<IReadOnlyList<Charger>> GetOfflineChargersAsync(TimeSpan timeoutThreshold, CancellationToken ct)
    {
        var thresholdTime = DateTime.UtcNow.Subtract(timeoutThreshold);
        return await _db.Chargers
            .Where(c => c.Status != ChargerStatus.OFFLINE && c.Status != ChargerStatus.FAULT && c.Status != ChargerStatus.MAINTENANCE)
            .Where(c => c.LastSeenAt == null || c.LastSeenAt < thresholdTime)
            .ToListAsync(ct);
    }
}