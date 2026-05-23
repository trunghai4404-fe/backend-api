using Backend.Domain.Enums;

namespace Backend.Application.DTOs.Pricing;

public record PricingRuleResponse(
    Guid Id,
    string Name,
    string? Description,
    PricingRuleType RuleType,
    PricingScopeType ScopeType,
    Guid? StationId,
    Guid? ChargerId,
    int Priority,
    decimal? Multiplier,
    decimal? FixedPricePerKwh,
    decimal? MinPricePerKwh,
    decimal? MaxPricePerKwh,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt,
    bool IsActive,
    Guid? CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<PricingTimeWindowResponse> TimeWindows,
    IReadOnlyList<PricingOccupancyRuleResponse> OccupancyRules,
    IReadOnlyList<PricingHolidayResponse> Holidays);

public record UpsertPricingRuleRequest(
    string Name,
    string? Description,
    PricingRuleType RuleType,
    PricingScopeType ScopeType,
    Guid? StationId,
    Guid? ChargerId,
    int Priority,
    decimal? Multiplier,
    decimal? FixedPricePerKwh,
    decimal? MinPricePerKwh,
    decimal? MaxPricePerKwh,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt,
    bool IsActive);

public record UpdatePricingRuleActiveRequest(bool IsActive);
public record ClonePricingRuleRequest(string Name);

public record PricingRuleListResponse(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<PricingRuleResponse> Items);

public record PricingTimeWindowResponse(
    Guid Id,
    Guid PricingRuleId,
    int? DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal Multiplier,
    decimal? FixedPricePerKwh,
    string? Label);

public record UpsertPricingTimeWindowRequest(
    int? DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal Multiplier,
    decimal? FixedPricePerKwh,
    string? Label);

public record PricingOccupancyRuleResponse(
    Guid Id,
    Guid PricingRuleId,
    decimal MinOccupancyRate,
    decimal MaxOccupancyRate,
    decimal Multiplier,
    string? Label);

public record UpsertPricingOccupancyRuleRequest(
    decimal MinOccupancyRate,
    decimal MaxOccupancyRate,
    decimal Multiplier,
    string? Label);

public record PricingHolidayResponse(
    Guid Id,
    Guid PricingRuleId,
    string Name,
    DateOnly HolidayDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    decimal Multiplier,
    decimal? FixedPricePerKwh);

public record UpsertPricingHolidayRequest(
    string Name,
    DateOnly HolidayDate,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    decimal Multiplier,
    decimal? FixedPricePerKwh);

public record PricingPreviewRequest(
    Guid ChargerId,
    Guid? StationId,
    DateTimeOffset? At,
    Guid? UserId);

public record PricingAppliedRuleDto(
    Guid? RuleId,
    PricingRuleType Type,
    string? Label,
    decimal Multiplier,
    decimal? FixedPricePerKwh,
    string Reason);

public record PricingCalculationResponse(
    Guid? LogId,
    Guid StationId,
    Guid ChargerId,
    decimal BasePricePerKwh,
    decimal FinalPricePerKwh,
    string Currency,
    bool IsDynamicPricing,
    decimal OccupancyRate,
    decimal TimeMultiplier,
    decimal OccupancyMultiplier,
    decimal HolidayMultiplier,
    string? PriceLabel,
    string Message,
    IReadOnlyList<PricingAppliedRuleDto> AppliedRules,
    string PricingSnapshotJson);

public record StationChargerPricesResponse(Guid StationId, IReadOnlyList<StationChargerPriceItem> Items);

public record StationChargerPriceItem(
    Guid ChargerId,
    string ChargerCode,
    string? DisplayName,
    ChargerStatus Status,
    decimal BasePricePerKwh,
    decimal FinalPricePerKwh,
    string Currency,
    string? PriceLabel);

public record PricingCalculationLogResponse(
    Guid Id,
    Guid UserId,
    Guid StationId,
    Guid ChargerId,
    Guid? SessionId,
    decimal BasePricePerKwh,
    decimal TimeMultiplier,
    decimal OccupancyMultiplier,
    decimal HolidayMultiplier,
    decimal FinalPricePerKwh,
    decimal OccupancyRate,
    string AppliedRulesJson,
    DateTimeOffset CalculatedAt);

public record PricingCalculationLogListResponse(
    int Page,
    int PageSize,
    long Total,
    IReadOnlyList<PricingCalculationLogResponse> Items);

public record UpdateDynamicPricingRequest(bool Enabled);
