using System.Text.Json;
using Backend.Application.DTOs.Pricing;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class PricingService
{
    private readonly IPricingRepository _pricing;
    private readonly IChargerRepository _chargers;
    private readonly IStationRepository _stations;
    private readonly ICurrentUserService _currentUser;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public PricingService(
        IPricingRepository pricing,
        IChargerRepository chargers,
        IStationRepository stations,
        ICurrentUserService currentUser)
    {
        _pricing = pricing;
        _chargers = chargers;
        _stations = stations;
        _currentUser = currentUser;
    }

    public async Task<PricingCalculationResponse> CalculatePriceAsync(Guid chargerId, Guid userId, DateTimeOffset at, CancellationToken ct = default)
    {
        var charger = await _chargers.FindByIdAsync(chargerId, ct)
            ?? throw new InvalidOperationException("Trụ sạc không tồn tại.");

        var basePrice = charger.PricePerKwh;
        var stationId = charger.StationId;
        var isDynamic = charger.DynamicPricingEnabled && charger.Station.DynamicPricingEnabled;
        var occupancyRate = await _pricing.GetStationOccupancyRateAsync(stationId, ct);

        var timeMultiplier = 1m;
        var occupancyMultiplier = 1m;
        var holidayMultiplier = 1m;
        decimal? fixedPrice = null;
        decimal? minPrice = null;
        decimal? maxPrice = null;
        var appliedRules = new List<PricingAppliedRuleDto>();

        if (isDynamic)
        {
            var localAt = at.ToOffset(TimeSpan.FromHours(7));
            var rules = await _pricing.GetActiveRulesForChargerAsync(stationId, chargerId, at, ct);
            CollectClampRules(rules, ref minPrice, ref maxPrice);

            if (ApplyTimeRule(rules, localAt, appliedRules) is { } time)
            {
                timeMultiplier = time.Multiplier;
                fixedPrice ??= time.FixedPricePerKwh;
            }

            if (ApplyOccupancyRule(rules, occupancyRate, appliedRules) is { } occupancy)
            {
                occupancyMultiplier = occupancy.Multiplier;
            }

            if (ApplyHolidayRule(rules, localAt, appliedRules) is { } holiday)
            {
                holidayMultiplier = holiday.Multiplier;
                fixedPrice ??= holiday.FixedPricePerKwh;
            }

            if (ApplyManualOverride(rules, appliedRules) is { } manualFixedPrice)
            {
                fixedPrice = manualFixedPrice;
            }
        }

        var calculated = fixedPrice ?? basePrice * timeMultiplier * occupancyMultiplier * holidayMultiplier;
        calculated = Clamp(calculated, minPrice, maxPrice);
        calculated = RoundToNearest100(calculated);

        var label = appliedRules.LastOrDefault(x => !string.IsNullOrWhiteSpace(x.Label))?.Label;
        var snapshot = new
        {
            basePricePerKwh = basePrice,
            timeMultiplier,
            occupancyMultiplier,
            holidayMultiplier,
            occupancyRate,
            finalPricePerKwh = calculated,
            isDynamicPricing = isDynamic,
            rules = appliedRules
        };
        var snapshotJson = JsonSerializer.Serialize(snapshot, JsonOptions);
        var appliedRulesJson = JsonSerializer.Serialize(appliedRules, JsonOptions);

        var log = new PricingCalculationLog
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            StationId = stationId,
            ChargerId = chargerId,
            BasePricePerKwh = basePrice,
            TimeMultiplier = timeMultiplier,
            OccupancyMultiplier = occupancyMultiplier,
            HolidayMultiplier = holidayMultiplier,
            FinalPricePerKwh = calculated,
            OccupancyRate = occupancyRate,
            AppliedRulesJson = appliedRulesJson,
            CalculatedAt = at
        };

        await _pricing.AddCalculationLogAsync(log, ct);
        await _pricing.SaveChangesAsync(ct);

        var message = label == null ? "Đang áp dụng giá cơ bản." : $"Đang áp dụng giá {label}.";
        return new PricingCalculationResponse(
            log.Id,
            stationId,
            chargerId,
            basePrice,
            calculated,
            "VND",
            isDynamic,
            occupancyRate,
            timeMultiplier,
            occupancyMultiplier,
            holidayMultiplier,
            label,
            message,
            appliedRules,
            snapshotJson);
    }

    public async Task<PricingRuleListResponse> SearchRulesAsync(
        PricingRuleType? ruleType,
        PricingScopeType? scopeType,
        Guid? stationId,
        Guid? chargerId,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (rules, total) = await _pricing.SearchRulesAsync(ruleType, scopeType, stationId, chargerId, isActive, page, pageSize, ct);
        return new PricingRuleListResponse(page, pageSize, total, rules.Select(MapRule).ToList());
    }

    public async Task AttachCalculationLogToSessionAsync(Guid logId, Guid sessionId, CancellationToken ct)
    {
        await _pricing.AttachCalculationLogToSessionAsync(logId, sessionId, ct);
        await _pricing.SaveChangesAsync(ct);
    }

    public async Task<PricingRuleResponse?> GetRuleAsync(Guid id, CancellationToken ct)
    {
        var rule = await _pricing.FindRuleByIdAsync(id, ct);
        return rule == null ? null : MapRule(rule);
    }

    public async Task<PricingRuleResponse> CreateRuleAsync(UpsertPricingRuleRequest req, CancellationToken ct)
    {
        ValidateRule(req);
        var rule = new PricingRule
        {
            Id = Guid.NewGuid(),
            Name = req.Name.Trim(),
            Description = req.Description,
            RuleType = req.RuleType,
            ScopeType = req.ScopeType,
            StationId = req.StationId,
            ChargerId = req.ChargerId,
            Priority = req.Priority,
            Multiplier = req.Multiplier,
            FixedPricePerKwh = req.FixedPricePerKwh,
            MinPricePerKwh = req.MinPricePerKwh,
            MaxPricePerKwh = req.MaxPricePerKwh,
            StartAt = req.StartAt,
            EndAt = req.EndAt,
            IsActive = req.IsActive,
            CreatedBy = _currentUser.UserId
        };

        await _pricing.AddRuleAsync(rule, ct);
        await _pricing.SaveChangesAsync(ct);
        return MapRule(rule);
    }

    public async Task<PricingRuleResponse> UpdateRuleAsync(Guid id, UpsertPricingRuleRequest req, CancellationToken ct)
    {
        ValidateRule(req);
        var rule = await _pricing.FindRuleByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Pricing rule không tồn tại.");

        rule.Name = req.Name.Trim();
        rule.Description = req.Description;
        rule.RuleType = req.RuleType;
        rule.ScopeType = req.ScopeType;
        rule.StationId = req.StationId;
        rule.ChargerId = req.ChargerId;
        rule.Priority = req.Priority;
        rule.Multiplier = req.Multiplier;
        rule.FixedPricePerKwh = req.FixedPricePerKwh;
        rule.MinPricePerKwh = req.MinPricePerKwh;
        rule.MaxPricePerKwh = req.MaxPricePerKwh;
        rule.StartAt = req.StartAt;
        rule.EndAt = req.EndAt;
        rule.IsActive = req.IsActive;

        await _pricing.SaveChangesAsync(ct);
        return MapRule(rule);
    }

    public async Task SetRuleActiveAsync(Guid id, bool isActive, CancellationToken ct)
    {
        var rule = await _pricing.FindRuleByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Pricing rule không tồn tại.");
        rule.IsActive = isActive;
        await _pricing.SaveChangesAsync(ct);
    }

    public async Task DeleteRuleAsync(Guid id, CancellationToken ct)
    {
        var rule = await _pricing.FindRuleByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Pricing rule không tồn tại.");
        _pricing.RemoveRule(rule);
        await _pricing.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PricingTimeWindowResponse>> GetTimeWindowsAsync(Guid ruleId, CancellationToken ct)
        => (await _pricing.GetTimeWindowsAsync(ruleId, ct)).Select(MapTimeWindow).ToList();

    public async Task<PricingTimeWindowResponse?> GetTimeWindowAsync(Guid id, CancellationToken ct)
    {
        var item = await _pricing.FindTimeWindowByIdAsync(id, ct);
        return item == null ? null : MapTimeWindow(item);
    }

    public async Task<PricingTimeWindowResponse> CreateTimeWindowAsync(Guid ruleId, UpsertPricingTimeWindowRequest req, CancellationToken ct)
    {
        await EnsureRuleExistsAsync(ruleId, PricingRuleType.TIME_BASED, ct);
        ValidateTimeWindow(req);
        var item = new PricingTimeWindow
        {
            Id = Guid.NewGuid(),
            PricingRuleId = ruleId,
            DayOfWeek = req.DayOfWeek,
            StartTime = req.StartTime,
            EndTime = req.EndTime,
            Multiplier = req.Multiplier,
            FixedPricePerKwh = req.FixedPricePerKwh,
            Label = req.Label
        };
        await _pricing.AddTimeWindowAsync(item, ct);
        await _pricing.SaveChangesAsync(ct);
        return MapTimeWindow(item);
    }

    public async Task<PricingTimeWindowResponse> UpdateTimeWindowAsync(Guid id, UpsertPricingTimeWindowRequest req, CancellationToken ct)
    {
        ValidateTimeWindow(req);
        var item = await _pricing.FindTimeWindowByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Khung giờ pricing không tồn tại.");
        item.DayOfWeek = req.DayOfWeek;
        item.StartTime = req.StartTime;
        item.EndTime = req.EndTime;
        item.Multiplier = req.Multiplier;
        item.FixedPricePerKwh = req.FixedPricePerKwh;
        item.Label = req.Label;
        await _pricing.SaveChangesAsync(ct);
        return MapTimeWindow(item);
    }

    public async Task DeleteTimeWindowAsync(Guid id, CancellationToken ct)
    {
        var item = await _pricing.FindTimeWindowByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Khung giờ pricing không tồn tại.");
        _pricing.RemoveTimeWindow(item);
        await _pricing.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PricingOccupancyRuleResponse>> GetOccupancyRulesAsync(Guid ruleId, CancellationToken ct)
        => (await _pricing.GetOccupancyRulesAsync(ruleId, ct)).Select(MapOccupancyRule).ToList();

    public async Task<PricingOccupancyRuleResponse?> GetOccupancyRuleAsync(Guid id, CancellationToken ct)
    {
        var item = await _pricing.FindOccupancyRuleByIdAsync(id, ct);
        return item == null ? null : MapOccupancyRule(item);
    }

    public async Task<PricingOccupancyRuleResponse> CreateOccupancyRuleAsync(Guid ruleId, UpsertPricingOccupancyRuleRequest req, CancellationToken ct)
    {
        await EnsureRuleExistsAsync(ruleId, PricingRuleType.OCCUPANCY_BASED, ct);
        ValidateOccupancyRule(req);
        var item = new PricingOccupancyRule
        {
            Id = Guid.NewGuid(),
            PricingRuleId = ruleId,
            MinOccupancyRate = req.MinOccupancyRate,
            MaxOccupancyRate = req.MaxOccupancyRate,
            Multiplier = req.Multiplier,
            Label = req.Label
        };
        await _pricing.AddOccupancyRuleAsync(item, ct);
        await _pricing.SaveChangesAsync(ct);
        return MapOccupancyRule(item);
    }

    public async Task<PricingOccupancyRuleResponse> UpdateOccupancyRuleAsync(Guid id, UpsertPricingOccupancyRuleRequest req, CancellationToken ct)
    {
        ValidateOccupancyRule(req);
        var item = await _pricing.FindOccupancyRuleByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Occupancy pricing rule không tồn tại.");
        item.MinOccupancyRate = req.MinOccupancyRate;
        item.MaxOccupancyRate = req.MaxOccupancyRate;
        item.Multiplier = req.Multiplier;
        item.Label = req.Label;
        await _pricing.SaveChangesAsync(ct);
        return MapOccupancyRule(item);
    }

    public async Task DeleteOccupancyRuleAsync(Guid id, CancellationToken ct)
    {
        var item = await _pricing.FindOccupancyRuleByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Occupancy pricing rule không tồn tại.");
        _pricing.RemoveOccupancyRule(item);
        await _pricing.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PricingHolidayResponse>> GetHolidaysAsync(Guid ruleId, CancellationToken ct)
        => (await _pricing.GetHolidaysAsync(ruleId, ct)).Select(MapHoliday).ToList();

    public async Task<PricingHolidayResponse?> GetHolidayAsync(Guid id, CancellationToken ct)
    {
        var item = await _pricing.FindHolidayByIdAsync(id, ct);
        return item == null ? null : MapHoliday(item);
    }

    public async Task<PricingHolidayResponse> CreateHolidayAsync(Guid ruleId, UpsertPricingHolidayRequest req, CancellationToken ct)
    {
        await EnsureRuleExistsAsync(ruleId, PricingRuleType.HOLIDAY, ct);
        ValidateHoliday(req);
        var item = new PricingHoliday
        {
            Id = Guid.NewGuid(),
            PricingRuleId = ruleId,
            Name = req.Name.Trim(),
            HolidayDate = req.HolidayDate,
            StartTime = req.StartTime,
            EndTime = req.EndTime,
            Multiplier = req.Multiplier,
            FixedPricePerKwh = req.FixedPricePerKwh
        };
        await _pricing.AddHolidayAsync(item, ct);
        await _pricing.SaveChangesAsync(ct);
        return MapHoliday(item);
    }

    public async Task<PricingHolidayResponse> UpdateHolidayAsync(Guid id, UpsertPricingHolidayRequest req, CancellationToken ct)
    {
        ValidateHoliday(req);
        var item = await _pricing.FindHolidayByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Holiday pricing không tồn tại.");
        item.Name = req.Name.Trim();
        item.HolidayDate = req.HolidayDate;
        item.StartTime = req.StartTime;
        item.EndTime = req.EndTime;
        item.Multiplier = req.Multiplier;
        item.FixedPricePerKwh = req.FixedPricePerKwh;
        await _pricing.SaveChangesAsync(ct);
        return MapHoliday(item);
    }

    public async Task DeleteHolidayAsync(Guid id, CancellationToken ct)
    {
        var item = await _pricing.FindHolidayByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Holiday pricing không tồn tại.");
        _pricing.RemoveHoliday(item);
        await _pricing.SaveChangesAsync(ct);
    }

    public async Task<PricingCalculationResponse> PreviewAsync(PricingPreviewRequest req, CancellationToken ct)
    {
        var at = req.At ?? DateTimeOffset.UtcNow;
        var userId = req.UserId ?? _currentUser.UserId ?? Guid.Empty;
        return await CalculatePriceAsync(req.ChargerId, userId, at, ct);
    }

    public async Task<StationChargerPricesResponse> GetStationChargerPricesAsync(Guid stationId, Guid userId, CancellationToken ct)
    {
        var (chargers, _) = await _chargers.GetByStationAsync(stationId, status: null, page: 1, pageSize: 100, ct);
        var items = new List<StationChargerPriceItem>();
        foreach (var charger in chargers)
        {
            var price = await CalculatePriceAsync(charger.Id, userId, DateTimeOffset.UtcNow, ct);
            items.Add(new StationChargerPriceItem(
                charger.Id,
                charger.ChargerCode,
                charger.DisplayName,
                charger.Status,
                price.BasePricePerKwh,
                price.FinalPricePerKwh,
                price.Currency,
                price.PriceLabel));
        }

        return new StationChargerPricesResponse(stationId, items);
    }

    public async Task<PricingCalculationLogListResponse> SearchLogsAsync(
        Guid? stationId,
        Guid? chargerId,
        Guid? userId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (logs, total) = await _pricing.SearchCalculationLogsAsync(stationId, chargerId, userId, from, to, page, pageSize, ct);
        return new PricingCalculationLogListResponse(page, pageSize, total, logs.Select(MapLog).ToList());
    }

    public async Task<PricingCalculationLogResponse?> GetLogAsync(Guid id, CancellationToken ct)
    {
        var log = await _pricing.FindCalculationLogByIdAsync(id, ct);
        return log == null ? null : MapLog(log);
    }

    public async Task SetStationDynamicPricingAsync(Guid stationId, bool enabled, CancellationToken ct)
    {
        var station = await _stations.FindByIdAsync(stationId, ct)
            ?? throw new InvalidOperationException("Trạm sạc không tồn tại.");
        station.DynamicPricingEnabled = enabled;
        await _stations.SaveChangesAsync(ct);
    }

    public async Task SetChargerDynamicPricingAsync(Guid chargerId, bool enabled, CancellationToken ct)
    {
        var charger = await _chargers.FindByIdAsync(chargerId, ct)
            ?? throw new InvalidOperationException("Trụ sạc không tồn tại.");
        charger.DynamicPricingEnabled = enabled;
        await _chargers.SaveChangesAsync(ct);
    }

    public async Task<PricingRuleResponse> CloneRuleAsync(Guid id, string name, CancellationToken ct)
    {
        var source = await _pricing.FindRuleByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Pricing rule không tồn tại.");
        if (string.IsNullOrWhiteSpace(name))
            throw new InvalidOperationException("Tên rule clone là bắt buộc.");

        var clone = new PricingRule
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Description = source.Description,
            RuleType = source.RuleType,
            ScopeType = source.ScopeType,
            StationId = source.StationId,
            ChargerId = source.ChargerId,
            Priority = source.Priority,
            Multiplier = source.Multiplier,
            FixedPricePerKwh = source.FixedPricePerKwh,
            MinPricePerKwh = source.MinPricePerKwh,
            MaxPricePerKwh = source.MaxPricePerKwh,
            StartAt = source.StartAt,
            EndAt = source.EndAt,
            IsActive = false,
            CreatedBy = _currentUser.UserId,
            TimeWindows = source.TimeWindows.Select(x => new PricingTimeWindow
            {
                Id = Guid.NewGuid(),
                DayOfWeek = x.DayOfWeek,
                StartTime = x.StartTime,
                EndTime = x.EndTime,
                Multiplier = x.Multiplier,
                FixedPricePerKwh = x.FixedPricePerKwh,
                Label = x.Label
            }).ToList(),
            OccupancyRules = source.OccupancyRules.Select(x => new PricingOccupancyRule
            {
                Id = Guid.NewGuid(),
                MinOccupancyRate = x.MinOccupancyRate,
                MaxOccupancyRate = x.MaxOccupancyRate,
                Multiplier = x.Multiplier,
                Label = x.Label
            }).ToList(),
            Holidays = source.Holidays.Select(x => new PricingHoliday
            {
                Id = Guid.NewGuid(),
                Name = x.Name,
                HolidayDate = x.HolidayDate,
                StartTime = x.StartTime,
                EndTime = x.EndTime,
                Multiplier = x.Multiplier,
                FixedPricePerKwh = x.FixedPricePerKwh
            }).ToList()
        };

        await _pricing.AddRuleAsync(clone, ct);
        await _pricing.SaveChangesAsync(ct);
        return MapRule(clone);
    }

    private static void CollectClampRules(IReadOnlyList<PricingRule> rules, ref decimal? minPrice, ref decimal? maxPrice)
    {
        foreach (var rule in rules)
        {
            if (rule.MinPricePerKwh.HasValue)
                minPrice = minPrice.HasValue ? Math.Max(minPrice.Value, rule.MinPricePerKwh.Value) : rule.MinPricePerKwh.Value;
            if (rule.MaxPricePerKwh.HasValue)
                maxPrice = maxPrice.HasValue ? Math.Min(maxPrice.Value, rule.MaxPricePerKwh.Value) : rule.MaxPricePerKwh.Value;
        }
    }

    private static PricingRuleApplication? ApplyTimeRule(IReadOnlyList<PricingRule> rules, DateTimeOffset at, List<PricingAppliedRuleDto> applied)
    {
        foreach (var rule in rules.Where(x => x.RuleType == PricingRuleType.TIME_BASED))
        {
            var window = rule.TimeWindows
                .Where(x => MatchesDay(x.DayOfWeek, at) && MatchesTime(x.StartTime, x.EndTime, TimeOnly.FromDateTime(at.DateTime)))
                .OrderByDescending(x => x.Multiplier)
                .FirstOrDefault();
            if (window == null) continue;

            var multiplier = window.Multiplier == 0 ? rule.Multiplier ?? 1m : window.Multiplier;
            applied.Add(new PricingAppliedRuleDto(rule.Id, PricingRuleType.TIME_BASED, window.Label, multiplier, window.FixedPricePerKwh,
                $"Khung giờ {window.StartTime:HH\\:mm} - {window.EndTime:HH\\:mm}"));
            return new PricingRuleApplication(multiplier, window.FixedPricePerKwh);
        }

        return null;
    }

    private static PricingRuleApplication? ApplyOccupancyRule(IReadOnlyList<PricingRule> rules, decimal occupancyRate, List<PricingAppliedRuleDto> applied)
    {
        foreach (var rule in rules.Where(x => x.RuleType == PricingRuleType.OCCUPANCY_BASED))
        {
            var detail = rule.OccupancyRules
                .Where(x => occupancyRate >= x.MinOccupancyRate && occupancyRate < x.MaxOccupancyRate)
                .OrderByDescending(x => x.Multiplier)
                .FirstOrDefault();
            if (detail == null && occupancyRate == 100m)
            {
                detail = rule.OccupancyRules
                    .Where(x => occupancyRate >= x.MinOccupancyRate && occupancyRate <= x.MaxOccupancyRate)
                    .OrderByDescending(x => x.Multiplier)
                    .FirstOrDefault();
            }
            if (detail == null) continue;

            applied.Add(new PricingAppliedRuleDto(rule.Id, PricingRuleType.OCCUPANCY_BASED, detail.Label, detail.Multiplier, null,
                $"Trạm đang sử dụng {occupancyRate:N0}% công suất"));
            return new PricingRuleApplication(detail.Multiplier, null);
        }

        return null;
    }

    private static PricingRuleApplication? ApplyHolidayRule(IReadOnlyList<PricingRule> rules, DateTimeOffset at, List<PricingAppliedRuleDto> applied)
    {
        var date = DateOnly.FromDateTime(at.DateTime);
        var time = TimeOnly.FromDateTime(at.DateTime);
        foreach (var rule in rules.Where(x => x.RuleType == PricingRuleType.HOLIDAY))
        {
            var holiday = rule.Holidays
                .Where(x => x.HolidayDate == date)
                .Where(x => !x.StartTime.HasValue || !x.EndTime.HasValue || MatchesTime(x.StartTime.Value, x.EndTime.Value, time))
                .OrderByDescending(x => x.Multiplier)
                .FirstOrDefault();
            if (holiday == null) continue;

            applied.Add(new PricingAppliedRuleDto(rule.Id, PricingRuleType.HOLIDAY, holiday.Name, holiday.Multiplier, holiday.FixedPricePerKwh,
                $"Ngày đặc biệt {holiday.Name}"));
            return new PricingRuleApplication(holiday.Multiplier, holiday.FixedPricePerKwh);
        }

        return null;
    }

    private static decimal? ApplyManualOverride(IReadOnlyList<PricingRule> rules, List<PricingAppliedRuleDto> applied)
    {
        var rule = rules.FirstOrDefault(x => x.RuleType == PricingRuleType.MANUAL_OVERRIDE && x.FixedPricePerKwh.HasValue);
        if (rule == null) return null;

        applied.Add(new PricingAppliedRuleDto(rule.Id, PricingRuleType.MANUAL_OVERRIDE, rule.Name, rule.Multiplier ?? 1m, rule.FixedPricePerKwh,
            "Admin thiết lập giá cố định"));
        return rule.FixedPricePerKwh;
    }

    private static bool MatchesDay(int? dayOfWeek, DateTimeOffset at)
    {
        return !dayOfWeek.HasValue || dayOfWeek.Value == (int)at.DayOfWeek;
    }

    private static bool MatchesTime(TimeOnly start, TimeOnly end, TimeOnly value)
    {
        if (start == end) return true;
        return start < end
            ? value >= start && value < end
            : value >= start || value < end;
    }

    private static decimal Clamp(decimal value, decimal? min, decimal? max)
    {
        if (min.HasValue && value < min.Value) value = min.Value;
        if (max.HasValue && value > max.Value) value = max.Value;
        return value;
    }

    private static decimal RoundToNearest100(decimal value)
    {
        return decimal.Round(value / 100m, 0, MidpointRounding.AwayFromZero) * 100m;
    }

    private async Task EnsureRuleExistsAsync(Guid ruleId, PricingRuleType expectedType, CancellationToken ct)
    {
        var rule = await _pricing.FindRuleByIdAsync(ruleId, ct)
            ?? throw new InvalidOperationException("Pricing rule không tồn tại.");
        if (rule.RuleType != expectedType)
            throw new InvalidOperationException($"Pricing rule phải có loại {expectedType}.");
    }

    private static void ValidateRule(UpsertPricingRuleRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) throw new InvalidOperationException("Tên pricing rule là bắt buộc.");
        if (req.ScopeType == PricingScopeType.STATION && !req.StationId.HasValue) throw new InvalidOperationException("stationId là bắt buộc với scope STATION.");
        if (req.ScopeType == PricingScopeType.CHARGER && !req.ChargerId.HasValue) throw new InvalidOperationException("chargerId là bắt buộc với scope CHARGER.");
        if (req.ScopeType == PricingScopeType.GLOBAL && (req.StationId.HasValue || req.ChargerId.HasValue)) throw new InvalidOperationException("GLOBAL scope không được gắn stationId hoặc chargerId.");
        if (req.StartAt.HasValue && req.EndAt.HasValue && req.StartAt.Value >= req.EndAt.Value) throw new InvalidOperationException("startAt phải nhỏ hơn endAt.");
        if (req.MinPricePerKwh.HasValue && req.MaxPricePerKwh.HasValue && req.MinPricePerKwh.Value > req.MaxPricePerKwh.Value) throw new InvalidOperationException("minPricePerKwh không được lớn hơn maxPricePerKwh.");
        if (req.Multiplier.HasValue && req.Multiplier.Value <= 0) throw new InvalidOperationException("multiplier phải lớn hơn 0.");
        if (req.FixedPricePerKwh.HasValue && req.FixedPricePerKwh.Value < 0) throw new InvalidOperationException("fixedPricePerKwh không hợp lệ.");
    }

    private static void ValidateTimeWindow(UpsertPricingTimeWindowRequest req)
    {
        if (req.DayOfWeek.HasValue && (req.DayOfWeek.Value < 0 || req.DayOfWeek.Value > 6)) throw new InvalidOperationException("dayOfWeek phải nằm trong khoảng 0-6.");
        if (req.Multiplier <= 0) throw new InvalidOperationException("multiplier phải lớn hơn 0.");
    }

    private static void ValidateOccupancyRule(UpsertPricingOccupancyRuleRequest req)
    {
        if (req.MinOccupancyRate < 0 || req.MaxOccupancyRate > 100 || req.MinOccupancyRate >= req.MaxOccupancyRate) throw new InvalidOperationException("Khoảng occupancy không hợp lệ.");
        if (req.Multiplier <= 0) throw new InvalidOperationException("multiplier phải lớn hơn 0.");
    }

    private static void ValidateHoliday(UpsertPricingHolidayRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) throw new InvalidOperationException("Tên ngày lễ là bắt buộc.");
        if (req.Multiplier <= 0) throw new InvalidOperationException("multiplier phải lớn hơn 0.");
    }

    private static PricingRuleResponse MapRule(PricingRule x) => new(
        x.Id,
        x.Name,
        x.Description,
        x.RuleType,
        x.ScopeType,
        x.StationId,
        x.ChargerId,
        x.Priority,
        x.Multiplier,
        x.FixedPricePerKwh,
        x.MinPricePerKwh,
        x.MaxPricePerKwh,
        x.StartAt,
        x.EndAt,
        x.IsActive,
        x.CreatedBy,
        x.CreatedAt,
        x.UpdatedAt,
        x.TimeWindows.Select(MapTimeWindow).ToList(),
        x.OccupancyRules.Select(MapOccupancyRule).ToList(),
        x.Holidays.Select(MapHoliday).ToList());

    private static PricingTimeWindowResponse MapTimeWindow(PricingTimeWindow x) => new(x.Id, x.PricingRuleId, x.DayOfWeek, x.StartTime, x.EndTime, x.Multiplier, x.FixedPricePerKwh, x.Label);

    private static PricingOccupancyRuleResponse MapOccupancyRule(PricingOccupancyRule x) => new(x.Id, x.PricingRuleId, x.MinOccupancyRate, x.MaxOccupancyRate, x.Multiplier, x.Label);

    private static PricingHolidayResponse MapHoliday(PricingHoliday x) => new(x.Id, x.PricingRuleId, x.Name, x.HolidayDate, x.StartTime, x.EndTime, x.Multiplier, x.FixedPricePerKwh);

    private static PricingCalculationLogResponse MapLog(PricingCalculationLog x) => new(
        x.Id,
        x.UserId,
        x.StationId,
        x.ChargerId,
        x.SessionId,
        x.BasePricePerKwh,
        x.TimeMultiplier,
        x.OccupancyMultiplier,
        x.HolidayMultiplier,
        x.FinalPricePerKwh,
        x.OccupancyRate,
        x.AppliedRulesJson,
        x.CalculatedAt);

    private record PricingRuleApplication(decimal Multiplier, decimal? FixedPricePerKwh);
}
