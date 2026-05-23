using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface IPricingRepository
{
    Task<(IReadOnlyList<PricingRule> rules, long total)> SearchRulesAsync(
        PricingRuleType? ruleType,
        PricingScopeType? scopeType,
        Guid? stationId,
        Guid? chargerId,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct);

    Task<IReadOnlyList<PricingRule>> GetActiveRulesForChargerAsync(Guid stationId, Guid chargerId, DateTimeOffset at, CancellationToken ct);
    Task<PricingRule?> FindRuleByIdAsync(Guid id, CancellationToken ct);
    Task AddRuleAsync(PricingRule rule, CancellationToken ct);
    void RemoveRule(PricingRule rule);

    Task<PricingTimeWindow?> FindTimeWindowByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PricingTimeWindow>> GetTimeWindowsAsync(Guid ruleId, CancellationToken ct);
    Task AddTimeWindowAsync(PricingTimeWindow item, CancellationToken ct);
    void RemoveTimeWindow(PricingTimeWindow item);

    Task<PricingOccupancyRule?> FindOccupancyRuleByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PricingOccupancyRule>> GetOccupancyRulesAsync(Guid ruleId, CancellationToken ct);
    Task AddOccupancyRuleAsync(PricingOccupancyRule item, CancellationToken ct);
    void RemoveOccupancyRule(PricingOccupancyRule item);

    Task<PricingHoliday?> FindHolidayByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<PricingHoliday>> GetHolidaysAsync(Guid ruleId, CancellationToken ct);
    Task AddHolidayAsync(PricingHoliday item, CancellationToken ct);
    void RemoveHoliday(PricingHoliday item);

    Task<decimal> GetStationOccupancyRateAsync(Guid stationId, CancellationToken ct);
    Task AddCalculationLogAsync(PricingCalculationLog log, CancellationToken ct);
    Task AttachCalculationLogToSessionAsync(Guid logId, Guid sessionId, CancellationToken ct);
    Task<(IReadOnlyList<PricingCalculationLog> logs, long total)> SearchCalculationLogsAsync(
        Guid? stationId,
        Guid? chargerId,
        Guid? userId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken ct);
    Task<PricingCalculationLog?> FindCalculationLogByIdAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
