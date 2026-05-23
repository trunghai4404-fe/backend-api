using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class PricingRepository : IPricingRepository
{
    private readonly AppDbContext _db;

    public PricingRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(IReadOnlyList<PricingRule> rules, long total)> SearchRulesAsync(
        PricingRuleType? ruleType,
        PricingScopeType? scopeType,
        Guid? stationId,
        Guid? chargerId,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

        var query = IncludeRuleDetails(_db.PricingRules.AsQueryable());

        if (ruleType.HasValue) query = query.Where(x => x.RuleType == ruleType.Value);
        if (scopeType.HasValue) query = query.Where(x => x.ScopeType == scopeType.Value);
        if (stationId.HasValue) query = query.Where(x => x.StationId == stationId.Value);
        if (chargerId.HasValue) query = query.Where(x => x.ChargerId == chargerId.Value);
        if (isActive.HasValue) query = query.Where(x => x.IsActive == isActive.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.Priority)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<IReadOnlyList<PricingRule>> GetActiveRulesForChargerAsync(Guid stationId, Guid chargerId, DateTimeOffset at, CancellationToken ct)
    {
        return await IncludeRuleDetails(_db.PricingRules)
            .Where(x => x.IsActive)
            .Where(x => !x.StartAt.HasValue || x.StartAt.Value <= at)
            .Where(x => !x.EndAt.HasValue || x.EndAt.Value >= at)
            .Where(x =>
                x.ScopeType == PricingScopeType.GLOBAL ||
                (x.ScopeType == PricingScopeType.STATION && x.StationId == stationId) ||
                (x.ScopeType == PricingScopeType.CHARGER && x.ChargerId == chargerId))
            .OrderByDescending(x => x.Priority)
            .ThenByDescending(x => x.CreatedAt)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public Task<PricingRule?> FindRuleByIdAsync(Guid id, CancellationToken ct)
    {
        return IncludeRuleDetails(_db.PricingRules).FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task AddRuleAsync(PricingRule rule, CancellationToken ct)
    {
        return _db.PricingRules.AddAsync(rule, ct).AsTask();
    }

    public void RemoveRule(PricingRule rule) => _db.PricingRules.Remove(rule);

    public Task<PricingTimeWindow?> FindTimeWindowByIdAsync(Guid id, CancellationToken ct)
        => _db.PricingTimeWindows.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<PricingTimeWindow>> GetTimeWindowsAsync(Guid ruleId, CancellationToken ct)
        => await _db.PricingTimeWindows.Where(x => x.PricingRuleId == ruleId).AsNoTracking().ToListAsync(ct);

    public Task AddTimeWindowAsync(PricingTimeWindow item, CancellationToken ct)
        => _db.PricingTimeWindows.AddAsync(item, ct).AsTask();

    public void RemoveTimeWindow(PricingTimeWindow item) => _db.PricingTimeWindows.Remove(item);

    public Task<PricingOccupancyRule?> FindOccupancyRuleByIdAsync(Guid id, CancellationToken ct)
        => _db.PricingOccupancyRules.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<PricingOccupancyRule>> GetOccupancyRulesAsync(Guid ruleId, CancellationToken ct)
        => await _db.PricingOccupancyRules.Where(x => x.PricingRuleId == ruleId).AsNoTracking().ToListAsync(ct);

    public Task AddOccupancyRuleAsync(PricingOccupancyRule item, CancellationToken ct)
        => _db.PricingOccupancyRules.AddAsync(item, ct).AsTask();

    public void RemoveOccupancyRule(PricingOccupancyRule item) => _db.PricingOccupancyRules.Remove(item);

    public Task<PricingHoliday?> FindHolidayByIdAsync(Guid id, CancellationToken ct)
        => _db.PricingHolidays.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<PricingHoliday>> GetHolidaysAsync(Guid ruleId, CancellationToken ct)
        => await _db.PricingHolidays.Where(x => x.PricingRuleId == ruleId).AsNoTracking().ToListAsync(ct);

    public Task AddHolidayAsync(PricingHoliday item, CancellationToken ct)
        => _db.PricingHolidays.AddAsync(item, ct).AsTask();

    public void RemoveHoliday(PricingHoliday item) => _db.PricingHolidays.Remove(item);

    public async Task<decimal> GetStationOccupancyRateAsync(Guid stationId, CancellationToken ct)
    {
        var activeStatuses = new[] { ChargerStatus.AVAILABLE, ChargerStatus.OCCUPIED, ChargerStatus.RESERVED };
        var busyStatuses = new[] { ChargerStatus.OCCUPIED, ChargerStatus.RESERVED };

        var total = await _db.Chargers.CountAsync(x => x.StationId == stationId && activeStatuses.Contains(x.Status), ct);
        if (total == 0) return 0m;

        var busy = await _db.Chargers.CountAsync(x => x.StationId == stationId && busyStatuses.Contains(x.Status), ct);
        return decimal.Round(busy * 100m / total, 2, MidpointRounding.AwayFromZero);
    }

    public Task AddCalculationLogAsync(PricingCalculationLog log, CancellationToken ct)
        => _db.PricingCalculationLogs.AddAsync(log, ct).AsTask();

    public async Task AttachCalculationLogToSessionAsync(Guid logId, Guid sessionId, CancellationToken ct)
    {
        var log = await _db.PricingCalculationLogs.FirstOrDefaultAsync(x => x.Id == logId, ct);
        if (log == null) return;
        log.SessionId = sessionId;
    }

    public async Task<(IReadOnlyList<PricingCalculationLog> logs, long total)> SearchCalculationLogsAsync(
        Guid? stationId,
        Guid? chargerId,
        Guid? userId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);

        var query = _db.PricingCalculationLogs.AsQueryable();
        if (stationId.HasValue) query = query.Where(x => x.StationId == stationId.Value);
        if (chargerId.HasValue) query = query.Where(x => x.ChargerId == chargerId.Value);
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        if (from.HasValue) query = query.Where(x => x.CalculatedAt >= from.Value);
        if (to.HasValue) query = query.Where(x => x.CalculatedAt <= to.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CalculatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<PricingCalculationLog?> FindCalculationLogByIdAsync(Guid id, CancellationToken ct)
        => _db.PricingCalculationLogs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);

    private static IQueryable<PricingRule> IncludeRuleDetails(IQueryable<PricingRule> query)
    {
        return query
            .Include(x => x.TimeWindows)
            .Include(x => x.OccupancyRules)
            .Include(x => x.Holidays);
    }
}
