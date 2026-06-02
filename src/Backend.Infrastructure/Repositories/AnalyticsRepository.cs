using Backend.Application.DTOs.Analytics;
using Backend.Application.Interfaces;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class AnalyticsRepository : IAnalyticsRepository
{
    private readonly AppDbContext _db;

    public AnalyticsRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardOverviewDto> GetDashboardOverviewAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var sessions = await ScopedSessions(f)
            .Select(x => new SessionRow(
                x.Id,
                x.UserId,
                x.ChargerId,
                x.Charger.StationId,
                x.State,
                x.StartAt,
                x.EndAt,
                x.EnergyKwh))
            .ToListAsync(ct);

        var sessionIds = sessions.Select(x => x.Id).ToHashSet();
        var paidInvoices = await _db.Invoices
            .AsNoTracking()
            .Where(x => x.Status == InvoiceStatus.PAID
                && x.PaidAt != null
                && x.PaidAt >= f.FromDateTime
                && x.PaidAt < f.ToDateTime
                && sessionIds.Contains(x.SessionId))
            .Select(x => new InvoiceAmountRow(x.SessionId, x.OriginalAmount, x.DiscountAmount, x.Amount))
            .ToListAsync(ct);

        var unpaidInvoiceQuery = _db.Invoices
            .AsNoTracking()
            .Where(x => x.Status == InvoiceStatus.UNPAID
                && x.CreatedAt >= f.FromDate
                && x.CreatedAt < f.ToDate);

        if (f.StationId.HasValue || f.ChargerId.HasValue)
        {
            unpaidInvoiceQuery = unpaidInvoiceQuery.Where(x =>
                (!f.ChargerId.HasValue || x.Session.ChargerId == f.ChargerId.Value) &&
                (!f.StationId.HasValue || x.Session.Charger.StationId == f.StationId.Value));
        }

        var unpaidInvoices = await unpaidInvoiceQuery
            .Select(x => new { x.Amount })
            .ToListAsync(ct);

        var walletTopup = await _db.PaymentTransactions
            .AsNoTracking()
            .Where(x => x.Type == PaymentType.TOPUP
                && x.Status == PaymentStatus.SUCCESS
                && x.CreatedAt >= f.FromDate
                && x.CreatedAt < f.ToDate)
            .SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;

        var bookings = await ScopedBookings(f)
            .Select(x => new BookingRow(x.Status, x.BookingFee))
            .ToListAsync(ct);

        var newUsers = await _db.Users
            .AsNoTracking()
            .LongCountAsync(x => x.CreatedAt >= f.FromDate && x.CreatedAt < f.ToDate, ct);

        var vouchers = await _db.UserVouchers
            .AsNoTracking()
            .Where(x => x.CreatedAt >= f.FromDate && x.CreatedAt < f.ToDate)
            .Select(x => x.Status)
            .ToListAsync(ct);

        var completedSessions = sessions.LongCount(x => IsCompletedSession(x.State));
        var totalSessions = sessions.LongCount();
        var avgMinutes = AverageMinutes(sessions);

        var summary = new DashboardSummaryDto(
            NetChargingRevenue: paidInvoices.Sum(x => x.Amount),
            GrossChargingRevenue: paidInvoices.Sum(x => x.OriginalAmount),
            TotalDiscountAmount: paidInvoices.Sum(x => x.DiscountAmount),
            TotalWalletTopup: walletTopup,
            TotalUnpaidAmount: unpaidInvoices.Sum(x => x.Amount),
            UnpaidInvoiceCount: unpaidInvoices.LongCount(),
            TotalSessions: totalSessions,
            CompletedSessions: completedSessions,
            FailedSessions: sessions.LongCount(x => x.State == SessionState.FAILED),
            RunningSessions: sessions.LongCount(x => x.State == SessionState.RUNNING),
            SessionSuccessRate: totalSessions == 0 ? 0m : Round(completedSessions / (decimal)totalSessions * 100m),
            TotalEnergyKwh: sessions.Sum(x => x.EnergyKwh),
            AvgChargingMinutes: avgMinutes,
            SuccessfulBookings: bookings.LongCount(x => IsSuccessfulBooking(x.Status)),
            TimeoutOrCancelledBookings: bookings.LongCount(x => IsCancelledBooking(x.Status)),
            BookingRevenue: bookings.Where(x => IsSuccessfulBooking(x.Status)).Sum(x => x.BookingFee),
            NewUsers: newUsers,
            IssuedVouchers: vouchers.LongCount(),
            UsedVouchers: vouchers.LongCount(x => x == UserVoucherStatus.USED));

        return new DashboardOverviewDto(f.Range, summary);
    }

    public async Task<TimeSeriesChartDto> GetRevenueTrendAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var rows = await _db.Invoices
            .AsNoTracking()
            .Where(i => i.Status == InvoiceStatus.PAID
                && i.PaidAt != null
                && i.PaidAt >= f.FromDateTime
                && i.PaidAt < f.ToDateTime
                && (!f.ChargerId.HasValue || i.Session.ChargerId == f.ChargerId.Value)
                && (!f.StationId.HasValue || i.Session.Charger.StationId == f.StationId.Value))
            .Select(i => new RevenueRow(i.PaidAt!.Value, i.OriginalAmount, i.DiscountAmount, i.Amount))
            .ToListAsync(ct);

        var grouped = rows
            .GroupBy(x => PeriodStart(AsOffset(x.PaidAt), f.GroupBy))
            .ToDictionary(
                x => x.Key,
                x => new
                {
                    Gross = x.Sum(v => v.OriginalAmount),
                    Discount = x.Sum(v => v.DiscountAmount),
                    Net = x.Sum(v => v.Amount),
                    Count = (decimal)x.LongCount(),
                    Avg = x.LongCount() == 0 ? 0m : x.Average(v => v.Amount)
                });

        var periods = BuildPeriods(f);
        return new TimeSeriesChartDto(
            "line",
            f.GroupBy,
            new[]
            {
                BuildSeries("grossRevenue", "Doanh thu trước khuyến mãi", "VND", periods, p => grouped.TryGetValue(p, out var v) ? v.Gross : 0m),
                BuildSeries("discountAmount", "Giảm giá", "VND", periods, p => grouped.TryGetValue(p, out var v) ? v.Discount : 0m),
                BuildSeries("netRevenue", "Doanh thu thuần", "VND", periods, p => grouped.TryGetValue(p, out var v) ? v.Net : 0m),
                BuildSeries("paidInvoiceCount", "Số hóa đơn đã thanh toán", "invoice", periods, p => grouped.TryGetValue(p, out var v) ? v.Count : 0m),
                BuildSeries("avgInvoiceValue", "Giá trị đơn trung bình", "VND", periods, p => grouped.TryGetValue(p, out var v) ? Round(v.Avg) : 0m)
            });
    }

    public async Task<TimeSeriesChartDto> GetWalletTopupsAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var rows = await _db.PaymentTransactions
            .AsNoTracking()
            .Where(x => x.Type == PaymentType.TOPUP
                && x.Status == PaymentStatus.SUCCESS
                && x.CreatedAt >= f.FromDate
                && x.CreatedAt < f.ToDate)
            .Select(x => new WalletTopupRow(x.CreatedAt, x.Amount))
            .ToListAsync(ct);

        var grouped = rows
            .GroupBy(x => PeriodStart(x.CreatedAt, f.GroupBy))
            .ToDictionary(
                x => x.Key,
                x => new
                {
                    Amount = x.Sum(v => v.Amount),
                    Count = (decimal)x.LongCount()
                });

        var periods = BuildPeriods(f);
        return new TimeSeriesChartDto(
            "line",
            f.GroupBy,
            new[]
            {
                BuildSeries("topupAmount", "Số tiền nạp ví", "VND", periods, p => grouped.TryGetValue(p, out var v) ? v.Amount : 0m),
                BuildSeries("topupCount", "Số lượt nạp ví", "transaction", periods, p => grouped.TryGetValue(p, out var v) ? v.Count : 0m)
            });
    }

    public async Task<StationPerformanceResponse> GetStationPerformanceAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var chargers = await ScopedChargers(f)
            .Select(c => new ChargerInfoRow(
                c.Id,
                c.StationId,
                c.Station.Name,
                c.ChargerCode,
                c.DisplayName,
                c.Status.ToString()))
            .ToListAsync(ct);

        var chargerIds = chargers.Select(x => x.ChargerId).ToHashSet();
        var sessions = await _db.ChargingSessions
            .AsNoTracking()
            .Where(x => x.StartAt != null
                && x.StartAt >= f.FromDateTime
                && x.StartAt < f.ToDateTime
                && chargerIds.Contains(x.ChargerId))
            .Select(x => new SessionRow(x.Id, x.UserId, x.ChargerId, Guid.Empty, x.State, x.StartAt, x.EndAt, x.EnergyKwh))
            .ToListAsync(ct);

        var sessionIds = sessions.Select(x => x.Id).ToHashSet();
        var invoiceMap = await _db.Invoices
            .AsNoTracking()
            .Where(x => x.Status == InvoiceStatus.PAID && sessionIds.Contains(x.SessionId))
            .Select(x => new InvoiceAmountRow(x.SessionId, x.OriginalAmount, x.DiscountAmount, x.Amount))
            .ToDictionaryAsync(x => x.SessionId, x => x, ct);

        var utilization = ComputeUtilization(f, sessions);

        var chargerItems = chargers
            .Select(c =>
            {
                var chargerSessions = sessions.Where(s => s.ChargerId == c.ChargerId).ToList();
                var netRevenue = chargerSessions.Sum(s => invoiceMap.TryGetValue(s.Id, out var invoice) ? invoice.Amount : 0m);
                return new ChargerPerformanceItemDto(
                    c.ChargerId,
                    c.ChargerCode,
                    c.DisplayName,
                    c.Status,
                    chargerSessions.LongCount(),
                    chargerSessions.LongCount(s => IsCompletedSession(s.State)),
                    chargerSessions.Sum(s => s.EnergyKwh),
                    netRevenue,
                    AverageMinutes(chargerSessions),
                    utilization.TryGetValue(c.ChargerId, out var u) ? u.UtilizationRate : 0m);
            })
            .ToList();

        var stationItems = chargers
            .GroupBy(x => new { x.StationId, x.StationName })
            .Select(g =>
            {
                var items = chargerItems.Where(x => g.Any(c => c.ChargerId == x.ChargerId)).ToList();
                var stationSessions = sessions.Where(s => g.Any(c => c.ChargerId == s.ChargerId)).ToList();
                return new StationPerformanceItemDto(
                    g.Key.StationId,
                    g.Key.StationName,
                    g.Count(),
                    items.Sum(x => x.TotalSessions),
                    items.Sum(x => x.CompletedSessions),
                    items.Sum(x => x.TotalEnergyKwh),
                    items.Sum(x => x.NetRevenue),
                    AverageMinutes(stationSessions),
                    items.Count == 0 ? 0m : Round(items.Average(x => x.UtilizationRate)),
                    items.OrderByDescending(x => x.TotalEnergyKwh).ToList());
            })
            .OrderByDescending(x => x.TotalEnergyKwh)
            .ToList();

        return new StationPerformanceResponse(f.Range, stationItems);
    }

    public async Task<ChargerUtilizationResponse> GetChargerUtilizationAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var chargers = await ScopedChargers(f)
            .Select(c => new ChargerInfoRow(
                c.Id,
                c.StationId,
                c.Station.Name,
                c.ChargerCode,
                c.DisplayName,
                c.Status.ToString()))
            .ToListAsync(ct);

        var chargerIds = chargers.Select(x => x.ChargerId).ToHashSet();
        var sessions = await _db.ChargingSessions
            .AsNoTracking()
            .Where(x => chargerIds.Contains(x.ChargerId)
                && x.StartAt != null
                && x.StartAt < f.ToDateTime
                && (x.EndAt ?? f.ToDateTime) > f.FromDateTime
                && (x.State == SessionState.RUNNING || x.State == SessionState.COMPLETE))
            .Select(x => new SessionRow(x.Id, x.UserId, x.ChargerId, Guid.Empty, x.State, x.StartAt, x.EndAt, x.EnergyKwh))
            .ToListAsync(ct);

        var utilization = ComputeUtilization(f, sessions);
        var periodSeconds = PeriodSeconds(f);

        var items = chargers
            .Select(c =>
            {
                var metric = utilization.TryGetValue(c.ChargerId, out var u)
                    ? u
                    : new UtilizationMetric(0m, 0m);

                return new ChargerUtilizationItemDto(
                    c.StationId,
                    c.StationName,
                    c.ChargerId,
                    c.ChargerCode,
                    c.DisplayName,
                    metric.ActiveSeconds,
                    periodSeconds,
                    metric.UtilizationRate);
            })
            .OrderByDescending(x => x.UtilizationRate)
            .ToList();

        return new ChargerUtilizationResponse(f.Range, items);
    }

    public async Task<BookingAnalyticsResponse> GetBookingAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var rows = await ScopedBookings(f)
            .Select(x => new BookingPeriodRow(x.StartTime, x.Status, x.BookingFee))
            .ToListAsync(ct);

        var grouped = rows
            .GroupBy(x => PeriodStart(AsOffset(x.StartTime), f.GroupBy))
            .ToDictionary(
                x => x.Key,
                x => new
                {
                    Total = x.LongCount(),
                    Successful = x.LongCount(v => IsSuccessfulBooking(v.Status)),
                    Pending = x.LongCount(v => v.Status == BookingStatus.Pending),
                    Cancelled = x.LongCount(v => IsCancelledBooking(v.Status)),
                    Fee = x.Sum(v => v.BookingFee)
                });

        var items = BuildPeriods(f)
            .Select(p =>
            {
                grouped.TryGetValue(p, out var v);
                return new BookingAnalyticsItemDto(
                    p,
                    v?.Total ?? 0,
                    v?.Successful ?? 0,
                    v?.Pending ?? 0,
                    v?.Cancelled ?? 0,
                    v?.Fee ?? 0m);
            })
            .ToList();

        return new BookingAnalyticsResponse(f.Range, items);
    }

    public async Task<TimeSeriesChartDto> GetOperationalTimeSeriesAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var rows = await ScopedSessions(f)
            .Select(x => new OperationalRow(
                x.Id,
                x.StartAt!.Value,
                x.State,
                x.EnergyKwh,
                x.Invoice != null && x.Invoice.Status == InvoiceStatus.PAID ? x.Invoice.Amount : 0m,
                x.Invoice != null && x.Invoice.Status == InvoiceStatus.PAID ? x.Invoice.DiscountAmount : 0m))
            .ToListAsync(ct);

        var grouped = rows
            .GroupBy(x => PeriodStart(AsOffset(x.StartAt), f.GroupBy))
            .ToDictionary(
                x => x.Key,
                x => new
                {
                    Sessions = (decimal)x.LongCount(),
                    Completed = (decimal)x.LongCount(v => IsCompletedSession(v.State)),
                    Energy = x.Sum(v => v.EnergyKwh),
                    Revenue = x.Sum(v => v.NetRevenue),
                    Discount = x.Sum(v => v.DiscountAmount)
                });

        var periods = BuildPeriods(f);
        return new TimeSeriesChartDto(
            "line",
            f.GroupBy,
            new[]
            {
                BuildSeries("totalSessions", "Tổng phiên sạc", "session", periods, p => grouped.TryGetValue(p, out var v) ? v.Sessions : 0m),
                BuildSeries("completedSessions", "Phiên hoàn thành", "session", periods, p => grouped.TryGetValue(p, out var v) ? v.Completed : 0m),
                BuildSeries("totalEnergyKwh", "Sản lượng điện", "kWh", periods, p => grouped.TryGetValue(p, out var v) ? v.Energy : 0m),
                BuildSeries("netRevenue", "Doanh thu thuần", "VND", periods, p => grouped.TryGetValue(p, out var v) ? v.Revenue : 0m),
                BuildSeries("discountAmount", "Giảm giá", "VND", periods, p => grouped.TryGetValue(p, out var v) ? v.Discount : 0m)
            });
    }

    public async Task<TimeSeriesChartDto> GetUserGrowthAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var rows = await _db.Users
            .AsNoTracking()
            .Where(x => x.CreatedAt >= f.FromDate && x.CreatedAt < f.ToDate)
            .Select(x => x.CreatedAt)
            .ToListAsync(ct);

        var grouped = rows
            .GroupBy(x => PeriodStart(x, f.GroupBy))
            .ToDictionary(x => x.Key, x => (decimal)x.LongCount());

        var periods = BuildPeriods(f);
        return new TimeSeriesChartDto(
            "line",
            f.GroupBy,
            new[]
            {
                BuildSeries("newUsers", "User mới", "user", periods, p => grouped.TryGetValue(p, out var v) ? v : 0m)
            });
    }

    public async Task<PieChartDto> GetMembershipDistributionAsync(CancellationToken ct)
    {
        var tiers = await _db.MembershipTiers
            .AsNoTracking()
            .OrderBy(x => x.Level)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.Name,
                x.Level,
                UserCount = _db.UserMemberships.LongCount(um => um.TierId == x.Id)
            })
            .ToListAsync(ct);

        var total = tiers.Sum(x => x.UserCount);
        var items = tiers
            .Select(x => new PieChartItemDto(
                x.Code,
                x.Name,
                x.UserCount,
                total == 0 ? 0m : Round(x.UserCount / (decimal)total * 100m)))
            .ToList();

        return new PieChartDto("pie", "Phan bo hang thanh vien", items);
    }

    public async Task<VoucherPerformanceResponse> GetVoucherPerformanceAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var templates = await _db.VoucherTemplates
            .AsNoTracking()
            .Select(x => new { x.Id, x.Name, x.Code })
            .ToListAsync(ct);

        var voucherStats = await _db.UserVouchers
            .AsNoTracking()
            .GroupBy(x => x.VoucherTemplateId)
            .Select(g => new
            {
                VoucherTemplateId = g.Key,
                Issued = g.LongCount(),
                Used = g.LongCount(x => x.Status == UserVoucherStatus.USED),
                Available = g.LongCount(x => x.Status == UserVoucherStatus.AVAILABLE),
                Expired = g.LongCount(x => x.Status == UserVoucherStatus.EXPIRED)
            })
            .ToListAsync(ct);

        var discountStats = await _db.Invoices
            .AsNoTracking()
            .Where(x => x.Status == InvoiceStatus.PAID
                && x.PaidAt != null
                && x.PaidAt >= f.FromDateTime
                && x.PaidAt < f.ToDateTime
                && x.UserVoucherId != null)
            .GroupBy(x => x.AppliedUserVoucher!.VoucherTemplateId)
            .Select(g => new
            {
                VoucherTemplateId = g.Key,
                Discount = g.Sum(x => x.DiscountAmount)
            })
            .ToListAsync(ct);

        var voucherMap = voucherStats.ToDictionary(x => x.VoucherTemplateId);
        var discountMap = discountStats.ToDictionary(x => x.VoucherTemplateId, x => x.Discount);

        var items = templates
            .Select(t =>
            {
                voucherMap.TryGetValue(t.Id, out var stats);
                var issued = stats?.Issued ?? 0;
                var used = stats?.Used ?? 0;
                return new VoucherPerformanceItemDto(
                    t.Id,
                    t.Name,
                    t.Code,
                    issued,
                    used,
                    stats?.Available ?? 0,
                    stats?.Expired ?? 0,
                    issued == 0 ? 0m : Round(used / (decimal)issued * 100m),
                    discountMap.TryGetValue(t.Id, out var discount) ? discount : 0m);
            })
            .OrderByDescending(x => x.TotalDiscountCost)
            .ToList();

        return new VoucherPerformanceResponse(f.Range, items);
    }

    private IQueryable<Backend.Domain.Entities.ChargingSession> ScopedSessions(NormalizedFilter f)
    {
        return _db.ChargingSessions
            .AsNoTracking()
            .Where(x => x.StartAt != null
                && x.StartAt >= f.FromDateTime
                && x.StartAt < f.ToDateTime
                && (!f.ChargerId.HasValue || x.ChargerId == f.ChargerId.Value)
                && (!f.StationId.HasValue || x.Charger.StationId == f.StationId.Value));
    }

    private IQueryable<Backend.Domain.Entities.Charger> ScopedChargers(NormalizedFilter f)
    {
        return _db.Chargers
            .AsNoTracking()
            .Where(x => (!f.ChargerId.HasValue || x.Id == f.ChargerId.Value)
                && (!f.StationId.HasValue || x.StationId == f.StationId.Value));
    }

    private IQueryable<Backend.Domain.Entities.Booking> ScopedBookings(NormalizedFilter f)
    {
        return _db.Bookings
            .AsNoTracking()
            .Where(x => x.StartTime >= f.FromDateTime
                && x.StartTime < f.ToDateTime
                && (!f.ChargerId.HasValue || x.ChargerId == f.ChargerId.Value)
                && (!f.StationId.HasValue || x.Charger.StationId == f.StationId.Value));
    }

    private static NormalizedFilter Normalize(AnalyticsFilterRequest filter)
    {
        var now = DateTimeOffset.UtcNow;
        var from = (filter.FromDate ?? new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero)).ToUniversalTime();
        var to = (filter.ToDate ?? now).ToUniversalTime();

        if (from >= to)
            throw new InvalidOperationException("fromDate phai nho hon toDate.");

        var groupBy = string.IsNullOrWhiteSpace(filter.GroupBy)
            ? "day"
            : filter.GroupBy.Trim().ToLowerInvariant();

        if (groupBy is not ("day" or "week" or "month" or "quarter"))
            throw new InvalidOperationException("groupBy chi nhan cac gia tri: day, week, month, quarter.");

        return new NormalizedFilter(
            from,
            to,
            groupBy,
            filter.StationId,
            filter.ChargerId,
            from.UtcDateTime,
            to.UtcDateTime,
            new AnalyticsRangeDto(from, to, groupBy, filter.StationId, filter.ChargerId));
    }

    private static IReadOnlyList<DateTimeOffset> BuildPeriods(NormalizedFilter f)
    {
        var result = new List<DateTimeOffset>();
        var cursor = PeriodStart(f.FromDate, f.GroupBy);
        var end = f.ToDate;

        while (cursor < end)
        {
            result.Add(cursor);
            cursor = f.GroupBy switch
            {
                "day" => cursor.AddDays(1),
                "week" => cursor.AddDays(7),
                "month" => cursor.AddMonths(1),
                "quarter" => cursor.AddMonths(3),
                _ => cursor.AddDays(1)
            };
        }

        return result;
    }

    private static ChartSeriesDto BuildSeries(
        string key,
        string label,
        string unit,
        IReadOnlyList<DateTimeOffset> periods,
        Func<DateTimeOffset, decimal> valueFactory)
    {
        return new ChartSeriesDto(
            key,
            label,
            unit,
            periods.Select(p => new ChartPointDto(p, Round(valueFactory(p)))).ToList());
    }

    private static DateTimeOffset PeriodStart(DateTimeOffset value, string groupBy)
    {
        var utc = value.ToUniversalTime();
        return groupBy switch
        {
            "day" => new DateTimeOffset(utc.Year, utc.Month, utc.Day, 0, 0, 0, TimeSpan.Zero),
            "week" => StartOfIsoWeek(utc),
            "month" => new DateTimeOffset(utc.Year, utc.Month, 1, 0, 0, 0, TimeSpan.Zero),
            "quarter" => new DateTimeOffset(utc.Year, ((utc.Month - 1) / 3) * 3 + 1, 1, 0, 0, 0, TimeSpan.Zero),
            _ => new DateTimeOffset(utc.Year, utc.Month, utc.Day, 0, 0, 0, TimeSpan.Zero)
        };
    }

    private static DateTimeOffset StartOfIsoWeek(DateTimeOffset value)
    {
        var daysFromMonday = ((int)value.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var monday = value.Date.AddDays(-daysFromMonday);
        return new DateTimeOffset(monday, TimeSpan.Zero);
    }

    private static DateTimeOffset AsOffset(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return new DateTimeOffset(utc);
    }

    private static bool IsCompletedSession(SessionState state) => state == SessionState.COMPLETE;
    private static bool IsSuccessfulBooking(BookingStatus status) => status is BookingStatus.Active or BookingStatus.Completed;
    private static bool IsCancelledBooking(BookingStatus status) => status == BookingStatus.Cancelled;

    private static decimal AverageMinutes(IEnumerable<SessionRow> sessions)
    {
        var durations = sessions
            .Select(x => new { x.StartAt, x.EndAt })
            .Where(x => x.StartAt is not null && x.EndAt is not null && x.EndAt.Value > x.StartAt.Value)
            .Select(x => (decimal)(x.EndAt!.Value - x.StartAt!.Value).TotalMinutes)
            .ToList();

        return durations.Count == 0 ? 0m : Round(durations.Average());
    }

    private static Dictionary<Guid, UtilizationMetric> ComputeUtilization(NormalizedFilter f, IEnumerable<SessionRow> sessions)
    {
        var periodSeconds = PeriodSeconds(f);

        return sessions
            .Where(x => x.StartAt.HasValue)
            .GroupBy(x => x.ChargerId)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var activeSeconds = g.Sum(x => OverlapSeconds(x.StartAt!.Value, x.EndAt, f.FromDateTime, f.ToDateTime));
                    return new UtilizationMetric(activeSeconds, periodSeconds == 0 ? 0m : Round(activeSeconds / periodSeconds * 100m));
                });
    }

    private static decimal OverlapSeconds(DateTime startAt, DateTime? endAt, DateTime from, DateTime to)
    {
        var start = startAt > from ? startAt : from;
        var end = (endAt ?? to) < to ? (endAt ?? to) : to;
        if (end <= start) return 0m;
        return (decimal)(end - start).TotalSeconds;
    }

    private static decimal PeriodSeconds(NormalizedFilter f) => (decimal)(f.ToDateTime - f.FromDateTime).TotalSeconds;
    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private record NormalizedFilter(
        DateTimeOffset FromDate,
        DateTimeOffset ToDate,
        string GroupBy,
        Guid? StationId,
        Guid? ChargerId,
        DateTime FromDateTime,
        DateTime ToDateTime,
        AnalyticsRangeDto Range);

    private record SessionRow(
        Guid Id,
        Guid UserId,
        Guid ChargerId,
        Guid StationId,
        SessionState State,
        DateTime? StartAt,
        DateTime? EndAt,
        decimal EnergyKwh);

    private record InvoiceAmountRow(Guid SessionId, decimal OriginalAmount, decimal DiscountAmount, decimal Amount);
    private record RevenueRow(DateTime PaidAt, decimal OriginalAmount, decimal DiscountAmount, decimal Amount);
    private record WalletTopupRow(DateTimeOffset CreatedAt, decimal Amount);
    private record BookingRow(BookingStatus Status, decimal BookingFee);
    private record BookingPeriodRow(DateTime StartTime, BookingStatus Status, decimal BookingFee);
    private record ChargerInfoRow(Guid ChargerId, Guid StationId, string StationName, string ChargerCode, string? DisplayName, string Status);
    private record OperationalRow(Guid SessionId, DateTime StartAt, SessionState State, decimal EnergyKwh, decimal NetRevenue, decimal DiscountAmount);
    private record UtilizationMetric(decimal ActiveSeconds, decimal UtilizationRate);

    public async Task<RevenueSummaryResponse> GetRevenueSummaryAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        // 1. Charging Revenue from paid invoices
        var paidInvoices = await (from i in _db.Invoices.AsNoTracking()
                                  join u in _db.Users.AsNoTracking() on i.Session.UserId equals u.Id
                                  where i.Status == InvoiceStatus.PAID
                                      && i.PaidAt != null
                                      && i.PaidAt >= f.FromDateTime
                                      && i.PaidAt < f.ToDateTime
                                      && (!f.ChargerId.HasValue || i.Session.ChargerId == f.ChargerId.Value)
                                      && (!f.StationId.HasValue || i.Session.Charger.StationId == f.StationId.Value)
                                  select new { 
                                      i.PaidAt, 
                                      i.OriginalAmount, 
                                      i.DiscountAmount, 
                                      i.Amount, 
                                      StationId = i.Session.Charger.StationId, 
                                      StationName = i.Session.Charger.Station.Name,
                                      UserId = i.Session.UserId,
                                      UserPhone = u.Phone,
                                      UserFullName = u.FullName
                                  })
                                  .ToListAsync(ct);


        var totalChargingGross = paidInvoices.Sum(x => x.OriginalAmount);
        var totalChargingDiscount = paidInvoices.Sum(x => x.DiscountAmount);
        var totalChargingNet = paidInvoices.Sum(x => x.Amount);
        var paidInvoiceCount = (long)paidInvoices.Count;

        // 2. Booking Revenue from completed/active bookings
        var bookings = await ScopedBookings(f)
            .Where(x => x.Status == BookingStatus.Completed || x.Status == BookingStatus.Active)
            .Select(x => new { 
                x.BookingFee, 
                StationId = x.Charger.StationId, 
                StationName = x.Charger.Station.Name,
                UserId = x.UserId,
                UserPhone = x.User.Phone,
                UserFullName = x.User.FullName,
                x.StartTime
            })
            .ToListAsync(ct);

        var totalBookingRevenue = bookings.Sum(x => x.BookingFee);

        // 3. Wallet Topups
        decimal totalTopupAmount = 0m;
        long topupCount = 0;
        if (!f.StationId.HasValue && !f.ChargerId.HasValue)
        {
            var topups = await _db.PaymentTransactions
                .AsNoTracking()
                .Where(x => x.Type == PaymentType.TOPUP
                    && x.Status == PaymentStatus.SUCCESS
                    && x.CreatedAt >= f.FromDate
                    && x.CreatedAt < f.ToDate)
                .Select(x => x.Amount)
                .ToListAsync(ct);

            totalTopupAmount = topups.Sum();
            topupCount = topups.Count;
        }

        // 4. Station Revenue breakdown
        var stationQuery = _db.Stations.AsNoTracking();
        if (f.StationId.HasValue)
        {
            stationQuery = stationQuery.Where(x => x.Id == f.StationId.Value);
        }
        var stations = await stationQuery.Select(x => new { x.Id, x.Name }).ToListAsync(ct);

        var stationRevenues = new List<StationRevenueItemDto>();
        foreach (var s in stations)
        {
            var sGross = paidInvoices.Where(x => x.StationId == s.Id).Sum(x => x.OriginalAmount);
            var sDiscount = paidInvoices.Where(x => x.StationId == s.Id).Sum(x => x.DiscountAmount);
            var sNet = paidInvoices.Where(x => x.StationId == s.Id).Sum(x => x.Amount);
            var sBooking = bookings.Where(x => x.StationId == s.Id).Sum(x => x.BookingFee);
            var sTotal = sNet + sBooking;

            stationRevenues.Add(new StationRevenueItemDto(
                s.Id,
                s.Name,
                sGross,
                sDiscount,
                sNet,
                sBooking,
                sTotal
            ));
        }
        stationRevenues = stationRevenues.OrderByDescending(x => x.TotalRevenue).ToList();

        // 5. Top 5 Spending Users
        var userSpendings = new Dictionary<Guid, (string? Phone, string? Name, decimal Amount)>();
        foreach (var inv in paidInvoices)
        {
            if (userSpendings.TryGetValue(inv.UserId, out var existing))
            {
                userSpendings[inv.UserId] = (inv.UserPhone, inv.UserFullName, existing.Amount + inv.Amount);
            }
            else
            {
                userSpendings[inv.UserId] = (inv.UserPhone, inv.UserFullName, inv.Amount);
            }
        }
        foreach (var b in bookings)
        {
            if (userSpendings.TryGetValue(b.UserId, out var existing))
            {
                userSpendings[b.UserId] = (b.UserPhone, b.UserFullName, existing.Amount + b.BookingFee);
            }
            else
            {
                userSpendings[b.UserId] = (b.UserPhone, b.UserFullName, b.BookingFee);
            }
        }

        var topUsers = userSpendings
            .Select(x => new UserSpendingItemDto(x.Key, x.Value.Phone, x.Value.Name, x.Value.Amount))
            .OrderByDescending(x => x.TotalSpent)
            .Take(5)
            .ToList();

        // 6. Combined Revenue Trend (Charging + Booking)
        var groupedCharging = paidInvoices
            .GroupBy(x => PeriodStart(AsOffset(x.PaidAt!.Value), f.GroupBy))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        var groupedBooking = bookings
            .GroupBy(x => PeriodStart(AsOffset(x.StartTime), f.GroupBy))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.BookingFee));

        var periods = BuildPeriods(f);
        var combinedRevenueTrend = new TimeSeriesChartDto(
            "line",
            f.GroupBy,
            new[]
            {
                BuildSeries("chargingNetRevenue", "Doanh thu sạc thuần", "VND", periods, p => groupedCharging.TryGetValue(p, out var v) ? v : 0m),
                BuildSeries("bookingRevenue", "Doanh thu đặt chỗ", "VND", periods, p => groupedBooking.TryGetValue(p, out var v) ? v : 0m),
                BuildSeries("totalRevenue", "Tổng doanh thu", "VND", periods, p => 
                    (groupedCharging.TryGetValue(p, out var vC) ? vC : 0m) + (groupedBooking.TryGetValue(p, out var vB) ? vB : 0m))
            });

        return new RevenueSummaryResponse(
            f.Range,
            totalChargingGross,
            totalChargingDiscount,
            totalChargingNet,
            totalBookingRevenue,
            totalTopupAmount,
            paidInvoiceCount,
            topupCount,
            stationRevenues,
            topUsers,
            combinedRevenueTrend
        );
    }

    public async Task<DynamicPricingAnalyticsResponse> GetDynamicPricingAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var query = _db.PricingCalculationLogs
            .AsNoTracking()
            .Where(x => x.CalculatedAt >= f.FromDate && x.CalculatedAt < f.ToDate);

        if (f.StationId.HasValue)
        {
            query = query.Where(x => x.StationId == f.StationId.Value);
        }
        if (f.ChargerId.HasValue)
        {
            query = query.Where(x => x.ChargerId == f.ChargerId.Value);
        }

        var logs = await query
            .Select(x => new
            {
                x.StationId,
                StationName = x.Station.Name,
                x.BasePricePerKwh,
                x.FinalPricePerKwh,
                x.TimeMultiplier,
                x.OccupancyMultiplier,
                x.HolidayMultiplier,
                x.OccupancyRate,
                x.CalculatedAt
            })
            .ToListAsync(ct);

        var totalCalculations = logs.Count;
        var avgBasePrice = totalCalculations == 0 ? 0m : Round(logs.Average(x => x.BasePricePerKwh));
        var avgFinalPrice = totalCalculations == 0 ? 0m : Round(logs.Average(x => x.FinalPricePerKwh));
        var avgTimeMultiplier = totalCalculations == 0 ? 0m : Round(logs.Average(x => x.TimeMultiplier));
        var avgOccupancyMultiplier = totalCalculations == 0 ? 0m : Round(logs.Average(x => x.OccupancyMultiplier));
        var avgHolidayMultiplier = totalCalculations == 0 ? 0m : Round(logs.Average(x => x.HolidayMultiplier));
        var avgOccupancyRate = totalCalculations == 0 ? 0m : Round(logs.Average(x => x.OccupancyRate));

        var appliedTime = logs.LongCount(x => x.TimeMultiplier != 1.0m);
        var appliedOccupancy = logs.LongCount(x => x.OccupancyMultiplier != 1.0m);
        var appliedHoliday = logs.LongCount(x => x.HolidayMultiplier != 1.0m);

        var summary = new DynamicPricingSummaryDto(
            totalCalculations,
            avgBasePrice,
            avgFinalPrice,
            avgTimeMultiplier,
            avgOccupancyMultiplier,
            avgHolidayMultiplier,
            avgOccupancyRate,
            appliedTime,
            appliedOccupancy,
            appliedHoliday
        );

        var stationItems = logs
            .GroupBy(x => new { x.StationId, x.StationName })
            .Select(g => new DynamicPricingStationItemDto(
                g.Key.StationId,
                g.Key.StationName,
                g.LongCount(),
                Round(g.Average(x => x.BasePricePerKwh)),
                Round(g.Average(x => x.FinalPricePerKwh)),
                Round(g.Average(x => x.TimeMultiplier)),
                Round(g.Average(x => x.OccupancyMultiplier)),
                Round(g.Average(x => x.HolidayMultiplier)),
                Round(g.Average(x => x.OccupancyRate))
            ))
            .OrderByDescending(x => x.TotalCalculations)
            .ToList();

        var groupedTrend = logs
            .GroupBy(x => PeriodStart(x.CalculatedAt, f.GroupBy))
            .ToDictionary(
                g => g.Key,
                g => new
                {
                    BasePrice = g.Average(x => x.BasePricePerKwh),
                    FinalPrice = g.Average(x => x.FinalPricePerKwh)
                }
            );

        var periods = BuildPeriods(f);
        var priceTrend = new TimeSeriesChartDto(
            "line",
            f.GroupBy,
            new[]
            {
                BuildSeries("basePrice", "Giá cơ bản trung bình", "VND/kWh", periods, p => groupedTrend.TryGetValue(p, out var v) ? Round((decimal)v.BasePrice) : 0m),
                BuildSeries("finalPrice", "Giá thực tế trung bình", "VND/kWh", periods, p => groupedTrend.TryGetValue(p, out var v) ? Round((decimal)v.FinalPrice) : 0m)
            }
        );

        return new DynamicPricingAnalyticsResponse(f.Range, summary, stationItems, priceTrend);
    }

    public async Task<NotificationAnalyticsResponse> GetNotificationAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var query = _db.Notifications
            .AsNoTracking()
            .Where(x => x.CreatedAt >= f.FromDate && x.CreatedAt < f.ToDate);

        var notifications = await query
            .Select(x => new
            {
                x.Id,
                x.Type,
                x.IsSent,
                x.IsRead,
                x.CreatedAt
            })
            .ToListAsync(ct);

        var total = notifications.Count;
        var sent = notifications.LongCount(x => x.IsSent);
        var pending = total - sent;
        var read = notifications.LongCount(x => x.IsRead);
        var unread = total - read;
        var readRate = sent == 0 ? 0m : Round((decimal)read / sent * 100m);

        var summary = new NotificationSummaryDto(
            total,
            sent,
            pending,
            read,
            unread,
            readRate
        );

        var typeBreakdown = notifications
            .GroupBy(x => x.Type)
            .Select(g => {
                var gTotal = g.LongCount();
                var gSent = g.LongCount(x => x.IsSent);
                var gRead = g.LongCount(x => x.IsRead);
                return new NotificationTypeItemDto(
                    g.Key.ToString(),
                    gTotal,
                    gSent,
                    gRead,
                    gSent == 0 ? 0m : Round((decimal)gRead / gSent * 100m)
                );
            })
            .OrderByDescending(x => x.Total)
            .ToList();

        var groupedTrend = notifications
            .GroupBy(x => PeriodStart(x.CreatedAt, f.GroupBy))
            .ToDictionary(
                g => g.Key,
                g => g.LongCount()
            );

        var periods = BuildPeriods(f);
        var volumeTrend = new TimeSeriesChartDto(
            "line",
            f.GroupBy,
            new[]
            {
                BuildSeries("notificationCount", "Số lượng thông báo tạo mới", "notification", periods, p => groupedTrend.TryGetValue(p, out var v) ? (decimal)v : 0m)
            }
        );

        return new NotificationAnalyticsResponse(f.Range, summary, typeBreakdown, volumeTrend);
    }

    public async Task<IReadOnlyList<PricingCalculationLogDto>> GetPricingLogsAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        var query = _db.PricingCalculationLogs
            .AsNoTracking()
            .Where(x => x.CalculatedAt >= f.FromDate && x.CalculatedAt < f.ToDate);

        if (f.StationId.HasValue)
        {
            query = query.Where(x => x.StationId == f.StationId.Value);
        }
        if (f.ChargerId.HasValue)
        {
            query = query.Where(x => x.ChargerId == f.ChargerId.Value);
        }

        return await query
            .OrderByDescending(x => x.CalculatedAt)
            .Select(x => new PricingCalculationLogDto(
                x.CalculatedAt,
                x.Station.Name,
                x.Charger.ChargerCode,
                x.Charger.DisplayName,
                x.BasePricePerKwh,
                x.TimeMultiplier,
                x.OccupancyMultiplier,
                x.HolidayMultiplier,
                x.FinalPricePerKwh,
                x.OccupancyRate
            ))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<NotificationLogDto>> GetNotificationLogsAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var f = Normalize(filter);

        return await _db.Notifications
            .AsNoTracking()
            .Where(x => x.CreatedAt >= f.FromDate && x.CreatedAt < f.ToDate)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new NotificationLogDto(
                x.CreatedAt,
                x.User != null ? x.User.Phone : null,
                x.User != null ? x.User.FullName : null,
                x.Title,
                x.Body,
                x.Type.ToString(),
                x.IsSent,
                x.SentAt,
                x.IsRead,
                x.ReadAt
            ))
            .ToListAsync(ct);
    }
}

