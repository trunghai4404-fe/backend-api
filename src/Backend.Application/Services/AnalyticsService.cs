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
}

