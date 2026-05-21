using Backend.Application.DTOs.Analytics;
using Backend.Application.DTOs.Common;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/admin/analytics")]
[Authorize(Roles = "ADMIN,OPERATOR")]
public class AdminAnalyticsController : ControllerBase
{
    private readonly AnalyticsService _analytics;

    public AdminAnalyticsController(AnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var res = await _analytics.GetDashboardOverviewAsync(Filter(fromDate, toDate, groupBy, stationId, chargerId), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("financial/revenue-trend")]
    public async Task<IActionResult> RevenueTrend(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var res = await _analytics.GetRevenueTrendAsync(Filter(fromDate, toDate, groupBy, stationId, chargerId), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("financial/wallet-topups")]
    public async Task<IActionResult> WalletTopups(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        CancellationToken ct)
    {
        var res = await _analytics.GetWalletTopupsAsync(Filter(fromDate, toDate, groupBy, null, null), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("operations/station-performance")]
    public async Task<IActionResult> StationPerformance(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var res = await _analytics.GetStationPerformanceAsync(Filter(fromDate, toDate, groupBy, stationId, chargerId), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("operations/charger-utilization")]
    public async Task<IActionResult> ChargerUtilization(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var res = await _analytics.GetChargerUtilizationAsync(Filter(fromDate, toDate, groupBy, stationId, chargerId), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("operations/time-series")]
    public async Task<IActionResult> OperationalTimeSeries(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var res = await _analytics.GetOperationalTimeSeriesAsync(Filter(fromDate, toDate, groupBy, stationId, chargerId), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("bookings")]
    public async Task<IActionResult> Bookings(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var res = await _analytics.GetBookingAnalyticsAsync(Filter(fromDate, toDate, groupBy, stationId, chargerId), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("customers/user-growth")]
    public async Task<IActionResult> UserGrowth(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        CancellationToken ct)
    {
        var res = await _analytics.GetUserGrowthAsync(Filter(fromDate, toDate, groupBy, null, null), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("customers/membership-distribution")]
    public async Task<IActionResult> MembershipDistribution(CancellationToken ct)
    {
        var res = await _analytics.GetMembershipDistributionAsync(ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("marketing/voucher-performance")]
    public async Task<IActionResult> VoucherPerformance(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        CancellationToken ct)
    {
        var res = await _analytics.GetVoucherPerformanceAsync(Filter(fromDate, toDate, groupBy, null, null), ct);
        return Ok(ApiResponse.Ok(res));
    }

    private static AnalyticsFilterRequest Filter(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        string? groupBy,
        Guid? stationId,
        Guid? chargerId)
    {
        return new AnalyticsFilterRequest(fromDate, toDate, groupBy, stationId, chargerId);
    }
}

