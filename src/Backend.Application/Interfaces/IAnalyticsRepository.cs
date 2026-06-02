using Backend.Application.DTOs.Analytics;

namespace Backend.Application.Interfaces;

public interface IAnalyticsRepository
{
    Task<DashboardOverviewDto> GetDashboardOverviewAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<TimeSeriesChartDto> GetRevenueTrendAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<TimeSeriesChartDto> GetWalletTopupsAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<StationPerformanceResponse> GetStationPerformanceAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<ChargerUtilizationResponse> GetChargerUtilizationAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<BookingAnalyticsResponse> GetBookingAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<TimeSeriesChartDto> GetOperationalTimeSeriesAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<TimeSeriesChartDto> GetUserGrowthAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<PieChartDto> GetMembershipDistributionAsync(CancellationToken ct);
    Task<VoucherPerformanceResponse> GetVoucherPerformanceAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<RevenueSummaryResponse> GetRevenueSummaryAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<DynamicPricingAnalyticsResponse> GetDynamicPricingAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<NotificationAnalyticsResponse> GetNotificationAnalyticsAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<IReadOnlyList<PricingCalculationLogDto>> GetPricingLogsAsync(AnalyticsFilterRequest filter, CancellationToken ct);
    Task<IReadOnlyList<NotificationLogDto>> GetNotificationLogsAsync(AnalyticsFilterRequest filter, CancellationToken ct);
}

