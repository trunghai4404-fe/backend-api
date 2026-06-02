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

    [HttpGet("financial/revenue-summary")]
    public async Task<IActionResult> RevenueSummary(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var res = await _analytics.GetRevenueSummaryAsync(Filter(fromDate, toDate, groupBy, stationId, chargerId), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("pricing")]
    public async Task<IActionResult> DynamicPricing(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var res = await _analytics.GetDynamicPricingAnalyticsAsync(Filter(fromDate, toDate, groupBy, stationId, chargerId), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        CancellationToken ct)
    {
        var res = await _analytics.GetNotificationAnalyticsAsync(Filter(fromDate, toDate, groupBy, null, null), ct);
        return Ok(ApiResponse.Ok(res));
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export(
        [FromQuery] string reportType,
        [FromQuery] string? format, // "csv" or "pdf"
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? groupBy,
        [FromQuery] Guid? stationId,
        [FromQuery] Guid? chargerId,
        CancellationToken ct)
    {
        var filter = Filter(fromDate, toDate, groupBy, stationId, chargerId);
        var isPdf = format?.Trim().ToLowerInvariant() == "pdf";
        
        byte[] fileBytes;
        string contentType = isPdf ? "application/pdf" : "text/csv";
        string fileName;
        
        var normalizedReportType = reportType.ToLowerInvariant();
        
        var fromStr = filter.FromDate?.ToString("yyyyMMdd") ?? "Start";
        var toStr = filter.ToDate?.ToString("yyyyMMdd") ?? "End";

        switch (normalizedReportType)
        {
            case "revenue":
                if (isPdf)
                {
                    var data = await _analytics.GetRevenueSummaryAsync(filter, ct);
                    fileBytes = Helpers.PdfReportHelper.GenerateRevenueSummaryPdf(data);
                    fileName = $"BaoCao_DoanhThu_{fromStr}_den_{toStr}.pdf";
                }
                else
                {
                    fileBytes = await GenerateRevenueCsvAsync(filter, ct);
                    fileName = $"BaoCao_DoanhThu_{fromStr}_den_{toStr}.csv";
                }
                break;
            case "revenue_summary":
                if (isPdf)
                {
                    var data = await _analytics.GetRevenueSummaryAsync(filter, ct);
                    fileBytes = Helpers.PdfReportHelper.GenerateRevenueSummaryPdf(data);
                    fileName = $"BaoCao_DoanhThu_TongHop_{fromStr}_den_{toStr}.pdf";
                }
                else
                {
                    fileBytes = await GenerateRevenueSummaryCsvAsync(filter, ct);
                    fileName = $"BaoCao_DoanhThu_TongHop_{fromStr}_den_{toStr}.csv";
                }
                break;
            case "pricing":
                if (isPdf)
                {
                    var data = await _analytics.GetDynamicPricingAnalyticsAsync(filter, ct);
                    var logs = await _analytics.GetPricingLogsAsync(filter, ct);
                    fileBytes = Helpers.PdfReportHelper.GeneratePricingPdf(data, logs);
                    fileName = $"BaoCao_GiaDong_{fromStr}_den_{toStr}.pdf";
                }
                else
                {
                    fileBytes = await GeneratePricingCsvAsync(filter, ct);
                    fileName = $"BaoCao_GiaDong_{fromStr}_den_{toStr}.csv";
                }
                break;
            case "notifications":
                if (isPdf)
                {
                    var data = await _analytics.GetNotificationAnalyticsAsync(filter, ct);
                    var logs = await _analytics.GetNotificationLogsAsync(filter, ct);
                    fileBytes = Helpers.PdfReportHelper.GenerateNotificationsPdf(data, logs);
                    fileName = $"BaoCao_ThongBao_{fromStr}_den_{toStr}.pdf";
                }
                else
                {
                    fileBytes = await GenerateNotificationsCsvAsync(filter, ct);
                    fileName = $"BaoCao_ThongBao_{fromStr}_den_{toStr}.csv";
                }
                break;
            case "stations":
                if (isPdf)
                {
                    var data = await _analytics.GetStationPerformanceAsync(filter, ct);
                    fileBytes = Helpers.PdfReportHelper.GenerateStationsPdf(data);
                    fileName = $"BaoCao_HieuSuatTram_{fromStr}_den_{toStr}.pdf";
                }
                else
                {
                    fileBytes = await GenerateStationsCsvAsync(filter, ct);
                    fileName = $"BaoCao_HieuSuatTram_{fromStr}_den_{toStr}.csv";
                }
                break;
            default:
                return BadRequest(ApiResponse.Fail("Loại báo cáo không hợp lệ. Chỉ chấp nhận: revenue, revenue_summary, pricing, notifications, stations", "INVALID_REPORT_TYPE"));
        }
        
        return File(fileBytes, contentType, fileName);
    }

    private async Task<byte[]> GenerateRevenueCsvAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var revenueTrend = await _analytics.GetRevenueTrendAsync(filter, ct);
        var walletTopups = await _analytics.GetWalletTopupsAsync(filter, ct);
        var bookings = await _analytics.GetBookingAnalyticsAsync(filter, ct);

        var periods = revenueTrend.Series.FirstOrDefault()?.Data.Select(x => x.Period).ToList() ?? new List<DateTimeOffset>();
        
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Chu kỳ,Doanh thu gốc (VND),Giảm giá (VND),Doanh thu sạc thuần (VND),Số hóa đơn sạc,Trung bình hóa đơn (VND),Doanh thu đặt chỗ (VND),Tiền nạp ví (VND)");

        var grossSeries = revenueTrend.Series.FirstOrDefault(s => s.Key == "grossRevenue")?.Data.ToDictionary(x => x.Period, x => x.Value);
        var discountSeries = revenueTrend.Series.FirstOrDefault(s => s.Key == "discountAmount")?.Data.ToDictionary(x => x.Period, x => x.Value);
        var netSeries = revenueTrend.Series.FirstOrDefault(s => s.Key == "netRevenue")?.Data.ToDictionary(x => x.Period, x => x.Value);
        var countSeries = revenueTrend.Series.FirstOrDefault(s => s.Key == "paidInvoiceCount")?.Data.ToDictionary(x => x.Period, x => x.Value);
        var avgSeries = revenueTrend.Series.FirstOrDefault(s => s.Key == "avgInvoiceValue")?.Data.ToDictionary(x => x.Period, x => x.Value);
        var topupAmountSeries = walletTopups.Series.FirstOrDefault(s => s.Key == "topupAmount")?.Data.ToDictionary(x => x.Period, x => x.Value);
        var bookingFeeMap = bookings.Items.ToDictionary(x => x.Period, x => x.TotalBookingFee);

        foreach (var p in periods)
        {
            var gross = grossSeries != null && grossSeries.TryGetValue(p, out var vGross) ? vGross : 0m;
            var discount = discountSeries != null && discountSeries.TryGetValue(p, out var vDiscount) ? vDiscount : 0m;
            var net = netSeries != null && netSeries.TryGetValue(p, out var vNet) ? vNet : 0m;
            var count = countSeries != null && countSeries.TryGetValue(p, out var vCount) ? (long)vCount : 0L;
            var avg = avgSeries != null && avgSeries.TryGetValue(p, out var vAvg) ? vAvg : 0m;
            var topup = topupAmountSeries != null && topupAmountSeries.TryGetValue(p, out var vTopup) ? vTopup : 0m;
            var booking = bookingFeeMap.TryGetValue(p, out var vBooking) ? vBooking : 0m;

            var periodStr = filter.GroupBy?.ToLowerInvariant() switch
            {
                "day" => p.ToString("yyyy-MM-dd"),
                "week" => $"Tuần {System.Globalization.CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(p.DateTime, System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat.CalendarWeekRule, DayOfWeek.Monday)}/{p.Year}",
                "month" => p.ToString("yyyy-MM"),
                "quarter" => $"Quý {(p.Month - 1) / 3 + 1}/{p.Year}",
                _ => p.ToString("yyyy-MM-dd")
            };

            sb.AppendLine($"{periodStr},{gross},{discount},{net},{count},{avg},{booking},{topup}");
        }

        return AddBomToCsv(sb.ToString());
    }

    private async Task<byte[]> GenerateRevenueSummaryCsvAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var data = await _analytics.GetRevenueSummaryAsync(filter, ct);
        
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("BÁO CÁO TỔNG HỢP DOANH THU");
        sb.AppendLine($"Khoảng thời gian,{data.Range.FromDate:yyyy-MM-dd HH:mm} đến {data.Range.ToDate:yyyy-MM-dd HH:mm}");
        sb.AppendLine($"Tổng doanh thu sạc thuần (VND),{data.TotalChargingNetRevenue}");
        sb.AppendLine($"Tổng doanh thu sạc gốc (VND),{data.TotalChargingGrossRevenue}");
        sb.AppendLine($"Tổng giảm giá sạc (VND),{data.TotalChargingDiscount}");
        sb.AppendLine($"Tổng doanh thu đặt chỗ (VND),{data.TotalBookingRevenue}");
        sb.AppendLine($"Tổng tiền nạp ví (VND),{data.TotalTopupAmount}");
        sb.AppendLine($"Tổng số hóa đơn sạc đã thanh toán,{data.PaidInvoiceCount}");
        sb.AppendLine($"Tổng số lượt nạp ví,{data.TopupCount}");
        sb.AppendLine();

        sb.AppendLine("DANH SÁCH DOANH THU THEO TRẠM SẠC");
        sb.AppendLine("Mã trạm sạc,Tên trạm sạc,Doanh thu sạc gốc (VND),Giảm giá (VND),Doanh thu sạc thuần (VND),Doanh thu đặt chỗ (VND),Tổng doanh thu (VND)");
        foreach (var r in data.StationRevenues)
        {
            sb.AppendLine($"{r.StationId},{EscapeCsv(r.StationName)},{r.ChargingGrossRevenue},{r.ChargingDiscount},{r.ChargingNetRevenue},{r.BookingRevenue},{r.TotalRevenue}");
        }
        sb.AppendLine();

        sb.AppendLine("TOP 5 KHÁCH HÀNG CHI TIÊU NHIỀU NHẤT");
        sb.AppendLine("Mã khách hàng,Số điện thoại,Họ và tên,Tổng chi tiêu (VND)");
        foreach (var u in data.TopUsers)
        {
            sb.AppendLine($"{u.UserId},{EscapeCsv(u.UserPhone ?? "")},{EscapeCsv(u.UserFullName ?? "")},{u.TotalSpent}");
        }

        return AddBomToCsv(sb.ToString());
    }

    private async Task<byte[]> GeneratePricingCsvAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var logs = await _analytics.GetPricingLogsAsync(filter, ct);

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Thời gian tính toán,Trạm sạc,Trụ sạc,Tên hiển thị,Giá cơ bản (VND),Hệ số thời gian,Hệ số lấp đầy,Hệ số ngày lễ,Tỷ lệ lấp đầy (%),Giá thực tế (VND)");

        foreach (var x in logs)
        {
            var timeStr = x.CalculatedAt.ToString("yyyy-MM-dd HH:mm:ss");
            var displayNameStr = EscapeCsv(x.ChargerDisplayName ?? "");
            var stationNameStr = EscapeCsv(x.StationName);
            var chargerCodeStr = EscapeCsv(x.ChargerCode);

            sb.AppendLine($"{timeStr},{stationNameStr},{chargerCodeStr},{displayNameStr},{x.BasePricePerKwh},{x.TimeMultiplier},{x.OccupancyMultiplier},{x.HolidayMultiplier},{x.OccupancyRate * 100m},{x.FinalPricePerKwh}");
        }

        return AddBomToCsv(sb.ToString());
    }

    private async Task<byte[]> GenerateNotificationsCsvAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var logs = await _analytics.GetNotificationLogsAsync(filter, ct);

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Thời gian tạo,Số điện thoại nhận,Tên người nhận,Tiêu đề,Nội dung,Loại thông báo,Đã gửi,Thời gian gửi,Đã đọc,Thời gian đọc");

        foreach (var x in logs)
        {
            var createdStr = x.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
            var phoneStr = EscapeCsv(x.UserPhone ?? "");
            var nameStr = EscapeCsv(x.UserFullName ?? "");
            var titleStr = EscapeCsv(x.Title);
            var bodyStr = EscapeCsv(x.Body);
            var typeStr = EscapeCsv(x.Type);
            var isSentStr = x.IsSent ? "Có" : "Không";
            var sentAtStr = x.SentAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "";
            var isReadStr = x.IsRead ? "Có" : "Không";
            var readAtStr = x.ReadAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "";

            sb.AppendLine($"{createdStr},{phoneStr},{nameStr},{titleStr},{bodyStr},{typeStr},{isSentStr},{sentAtStr},{isReadStr},{readAtStr}");
        }

        return AddBomToCsv(sb.ToString());
    }

    private async Task<byte[]> GenerateStationsCsvAsync(AnalyticsFilterRequest filter, CancellationToken ct)
    {
        var stationsReport = await _analytics.GetStationPerformanceAsync(filter, ct);

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Tên trạm sạc,Số lượng trụ,Tổng số phiên sạc,Phiên sạc thành công,Điện năng tiêu thụ (kWh),Doanh thu sạc (VND),Thời gian sạc TB (phút),Hiệu suất sử dụng (%)");

        foreach (var x in stationsReport.Items)
        {
            var nameStr = EscapeCsv(x.StationName);
            sb.AppendLine($"{nameStr},{x.TotalChargers},{x.TotalSessions},{x.CompletedSessions},{x.TotalEnergyKwh},{x.NetRevenue},{x.AvgDurationMinutes},{x.UtilizationRate}");
        }

        return AddBomToCsv(sb.ToString());
    }

    private static byte[] AddBomToCsv(string csvContent)
    {
        var bom = new byte[] { 0xEF, 0xBB, 0xBF };
        var contentBytes = System.Text.Encoding.UTF8.GetBytes(csvContent);
        
        var result = new byte[bom.Length + contentBytes.Length];
        Buffer.BlockCopy(bom, 0, result, 0, bom.Length);
        Buffer.BlockCopy(contentBytes, 0, result, bom.Length, contentBytes.Length);
        
        return result;
    }

    private static string EscapeCsv(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        if (val.Contains(",") || val.Contains("\"") || val.Contains("\n") || val.Contains("\r"))
        {
            return $"\"{val.Replace("\"", "\"\"")}\"";
        }
        return val;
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

