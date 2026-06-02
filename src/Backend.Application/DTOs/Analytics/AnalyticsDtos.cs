namespace Backend.Application.DTOs.Analytics;

public record AnalyticsFilterRequest(
    DateTimeOffset? FromDate,
    DateTimeOffset? ToDate,
    string? GroupBy,
    Guid? StationId,
    Guid? ChargerId);

public record AnalyticsRangeDto(
    DateTimeOffset FromDate,
    DateTimeOffset ToDate,
    string GroupBy,
    Guid? StationId,
    Guid? ChargerId);

public record DashboardOverviewDto(
    AnalyticsRangeDto Range,
    DashboardSummaryDto Summary);

public record DashboardSummaryDto(
    decimal NetChargingRevenue,
    decimal GrossChargingRevenue,
    decimal TotalDiscountAmount,
    decimal TotalWalletTopup,
    decimal TotalUnpaidAmount,
    long UnpaidInvoiceCount,
    long TotalSessions,
    long CompletedSessions,
    long FailedSessions,
    long RunningSessions,
    decimal SessionSuccessRate,
    decimal TotalEnergyKwh,
    decimal AvgChargingMinutes,
    long SuccessfulBookings,
    long TimeoutOrCancelledBookings,
    decimal BookingRevenue,
    long NewUsers,
    long IssuedVouchers,
    long UsedVouchers);

public record TimeSeriesChartDto(
    string ChartType,
    string GroupBy,
    IReadOnlyList<ChartSeriesDto> Series);

public record ChartSeriesDto(
    string Key,
    string Label,
    string Unit,
    IReadOnlyList<ChartPointDto> Data);

public record ChartPointDto(
    DateTimeOffset Period,
    decimal Value);

public record PieChartDto(
    string ChartType,
    string Title,
    IReadOnlyList<PieChartItemDto> Data);

public record PieChartItemDto(
    string Key,
    string Label,
    long Value,
    decimal Percentage);

public record StationPerformanceResponse(
    AnalyticsRangeDto Range,
    IReadOnlyList<StationPerformanceItemDto> Items);

public record StationPerformanceItemDto(
    Guid StationId,
    string StationName,
    int TotalChargers,
    long TotalSessions,
    long CompletedSessions,
    decimal TotalEnergyKwh,
    decimal NetRevenue,
    decimal AvgDurationMinutes,
    decimal UtilizationRate,
    IReadOnlyList<ChargerPerformanceItemDto> Chargers);

public record ChargerPerformanceItemDto(
    Guid ChargerId,
    string ChargerCode,
    string? DisplayName,
    string Status,
    long TotalSessions,
    long CompletedSessions,
    decimal TotalEnergyKwh,
    decimal NetRevenue,
    decimal AvgDurationMinutes,
    decimal UtilizationRate);

public record ChargerUtilizationResponse(
    AnalyticsRangeDto Range,
    IReadOnlyList<ChargerUtilizationItemDto> Items);

public record ChargerUtilizationItemDto(
    Guid StationId,
    string StationName,
    Guid ChargerId,
    string ChargerCode,
    string? DisplayName,
    decimal ActiveSeconds,
    decimal PeriodSeconds,
    decimal UtilizationRate);

public record BookingAnalyticsResponse(
    AnalyticsRangeDto Range,
    IReadOnlyList<BookingAnalyticsItemDto> Items);

public record BookingAnalyticsItemDto(
    DateTimeOffset Period,
    long TotalBookings,
    long SuccessfulBookings,
    long PendingBookings,
    long TimeoutOrCancelledBookings,
    decimal TotalBookingFee);

public record VoucherPerformanceResponse(
    AnalyticsRangeDto Range,
    IReadOnlyList<VoucherPerformanceItemDto> Items);

public record VoucherPerformanceItemDto(
    Guid VoucherTemplateId,
    string VoucherName,
    string VoucherCode,
    long IssuedCount,
    long UsedCount,
    long AvailableCount,
    long ExpiredCount,
    decimal UsageRate,
    decimal TotalDiscountCost);

public record RevenueSummaryResponse(
    AnalyticsRangeDto Range,
    decimal TotalChargingGrossRevenue,
    decimal TotalChargingDiscount,
    decimal TotalChargingNetRevenue,
    decimal TotalBookingRevenue,
    decimal TotalTopupAmount,
    long PaidInvoiceCount,
    long TopupCount,
    IReadOnlyList<StationRevenueItemDto> StationRevenues,
    IReadOnlyList<UserSpendingItemDto> TopUsers,
    TimeSeriesChartDto CombinedRevenueTrend
);

public record StationRevenueItemDto(
    Guid StationId,
    string StationName,
    decimal ChargingGrossRevenue,
    decimal ChargingDiscount,
    decimal ChargingNetRevenue,
    decimal BookingRevenue,
    decimal TotalRevenue
);

public record UserSpendingItemDto(
    Guid UserId,
    string? UserPhone,
    string? UserFullName,
    decimal TotalSpent
);

public record DynamicPricingAnalyticsResponse(
    AnalyticsRangeDto Range,
    DynamicPricingSummaryDto Summary,
    IReadOnlyList<DynamicPricingStationItemDto> StationItems,
    TimeSeriesChartDto PriceTrend
);

public record DynamicPricingSummaryDto(
    long TotalCalculations,
    decimal AvgBasePrice,
    decimal AvgFinalPrice,
    decimal AvgTimeMultiplier,
    decimal AvgOccupancyMultiplier,
    decimal AvgHolidayMultiplier,
    decimal AvgOccupancyRate,
    long AppliedTimeMultiplierCount,
    long AppliedOccupancyMultiplierCount,
    long AppliedHolidayMultiplierCount
);

public record DynamicPricingStationItemDto(
    Guid StationId,
    string StationName,
    long TotalCalculations,
    decimal AvgBasePrice,
    decimal AvgFinalPrice,
    decimal AvgTimeMultiplier,
    decimal AvgOccupancyMultiplier,
    decimal AvgHolidayMultiplier,
    decimal AvgOccupancyRate
);

public record PricingCalculationLogDto(
    DateTimeOffset CalculatedAt,
    string StationName,
    string ChargerCode,
    string? ChargerDisplayName,
    decimal BasePricePerKwh,
    decimal TimeMultiplier,
    decimal OccupancyMultiplier,
    decimal HolidayMultiplier,
    decimal FinalPricePerKwh,
    decimal OccupancyRate
);

public record NotificationAnalyticsResponse(
    AnalyticsRangeDto Range,
    NotificationSummaryDto Summary,
    IReadOnlyList<NotificationTypeItemDto> TypeBreakdown,
    TimeSeriesChartDto NotificationVolumeTrend
);

public record NotificationSummaryDto(
    long TotalNotifications,
    long SentCount,
    long PendingCount,
    long ReadCount,
    long UnreadCount,
    decimal ReadRate
);

public record NotificationTypeItemDto(
    string Type,
    long Total,
    long Sent,
    long Read,
    decimal ReadRate
);

public record NotificationLogDto(
    DateTimeOffset CreatedAt,
    string? UserPhone,
    string? UserFullName,
    string Title,
    string Body,
    string Type,
    bool IsSent,
    DateTimeOffset? SentAt,
    bool IsRead,
    DateTimeOffset? ReadAt
);


