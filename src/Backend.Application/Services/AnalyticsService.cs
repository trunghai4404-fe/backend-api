using Backend.Application.DTOs.Analytics;
using Backend.Application.Interfaces;

namespace Backend.Application.Services;

public class AnalyticsService
{
    private readonly IAnalyticsRepository _analytics;

    public AnalyticsService(IAnalyticsRepository analytics)
    {
        _analytics = analytics;
    }

    public Task<DashboardOverviewDto> GetDashboardOverviewAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetDashboardOverviewAsync(filter, ct);

    public Task<TimeSeriesChartDto> GetRevenueTrendAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetRevenueTrendAsync(filter, ct);

    public Task<TimeSeriesChartDto> GetWalletTopupsAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetWalletTopupsAsync(filter, ct);

    public Task<StationPerformanceResponse> GetStationPerformanceAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetStationPerformanceAsync(filter, ct);

    public Task<ChargerUtilizationResponse> GetChargerUtilizationAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetChargerUtilizationAsync(filter, ct);

    public Task<BookingAnalyticsResponse> GetBookingAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetBookingAnalyticsAsync(filter, ct);

    public Task<TimeSeriesChartDto> GetOperationalTimeSeriesAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetOperationalTimeSeriesAsync(filter, ct);

    public Task<TimeSeriesChartDto> GetUserGrowthAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetUserGrowthAsync(filter, ct);

    public Task<PieChartDto> GetMembershipDistributionAsync(CancellationToken ct) =>
        _analytics.GetMembershipDistributionAsync(ct);

    public Task<VoucherPerformanceResponse> GetVoucherPerformanceAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetVoucherPerformanceAsync(filter, ct);

    public Task<RevenueSummaryResponse> GetRevenueSummaryAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetRevenueSummaryAsync(filter, ct);

    public Task<DynamicPricingAnalyticsResponse> GetDynamicPricingAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetDynamicPricingAnalyticsAsync(filter, ct);

    public Task<NotificationAnalyticsResponse> GetNotificationAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetNotificationAnalyticsAsync(filter, ct);

    public Task<IReadOnlyList<PricingCalculationLogDto>> GetPricingLogsAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetPricingLogsAsync(filter, ct);

    public Task<IReadOnlyList<NotificationLogDto>> GetNotificationLogsAsync(AnalyticsFilterRequest filter, CancellationToken ct) =>
        _analytics.GetNotificationLogsAsync(filter, ct);
}

