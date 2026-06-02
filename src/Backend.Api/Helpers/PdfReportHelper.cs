using PdfSharp.Pdf;
using PdfSharp.Drawing;
using Backend.Application.DTOs.Analytics;
using System.IO;

namespace Backend.Api.Helpers;

public static class PdfReportHelper
{
    private const double PageWidth = 595; // A4
    private const double PageHeight = 842; // A4
    private const double Margin = 40;
    private const double ContentWidth = PageWidth - 2 * Margin;

    public static byte[] GenerateRevenueSummaryPdf(RevenueSummaryResponse data)
    {
        var document = new PdfDocument();
        document.Info.Title = "Báo cáo doanh thu chi tiết";
        
        var page = document.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double currentY = Margin;

        // 1. Draw Title
        DrawHeaderTitle(gfx, ref currentY, "BÁO CÁO THỐNG KÊ DOANH THU");

        // 2. Draw Filter Range Info
        DrawFilterRange(gfx, ref currentY, data.Range);

        // 3. Draw Summary Metric Cards
        gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(248, 249, 250)), Margin, currentY, ContentWidth, 80);
        gfx.DrawRectangle(new XPen(XColor.FromArgb(222, 226, 230), 0.8), Margin, currentY, ContentWidth, 80);

        var fontCardTitle = new XFont("Arial", 9, XFontStyleEx.Regular);
        var fontCardVal = new XFont("Arial", 12, XFontStyleEx.Bold);
        var brushText = new XSolidBrush(XColor.FromArgb(52, 73, 94));

        // Column 1: Charging Net
        gfx.DrawString("Doanh thu sạc thuần", fontCardTitle, brushText, new XPoint(Margin + 15, currentY + 25));
        gfx.DrawString(FormatMoney(data.TotalChargingNetRevenue), fontCardVal, XBrushes.Black, new XPoint(Margin + 15, currentY + 45));

        // Column 2: Booking Fee
        gfx.DrawString("Doanh thu đặt chỗ", fontCardTitle, brushText, new XPoint(Margin + 195, currentY + 25));
        gfx.DrawString(FormatMoney(data.TotalBookingRevenue), fontCardVal, XBrushes.Black, new XPoint(Margin + 195, currentY + 45));

        // Column 3: Topup Amount
        gfx.DrawString("Tổng tiền nạp ví", fontCardTitle, brushText, new XPoint(Margin + 365, currentY + 25));
        gfx.DrawString(FormatMoney(data.TotalTopupAmount), fontCardVal, XBrushes.Black, new XPoint(Margin + 365, currentY + 45));

        currentY += 105;

        // 4. Station Revenue Table
        var fontSecTitle = new XFont("Arial", 11, XFontStyleEx.Bold);
        gfx.DrawString("1. Phân bổ doanh thu theo trạm sạc", fontSecTitle, XBrushes.Black, new XPoint(Margin, currentY));
        currentY += 15;

        string[] headers = { "Tên trạm sạc", "DT Sạc gốc", "Giảm giá", "DT Sạc thuần", "DT Đặt chỗ", "Tổng doanh thu" };
        double[] widths = { 155, 70, 60, 70, 70, 90 }; // Sum = 515

        DrawTable(document, ref page, ref gfx, ref currentY, headers, widths, data.StationRevenues, (item, g, y, w) =>
        {
            var fontVal = new XFont("Arial", 8, XFontStyleEx.Regular);
            double curX = Margin;
            
            g.DrawString(TruncateText(item.StationName, 26), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[0];
            g.DrawString(FormatMoney(item.ChargingGrossRevenue), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[1];
            g.DrawString(FormatMoney(item.ChargingDiscount), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[2];
            g.DrawString(FormatMoney(item.ChargingNetRevenue), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[3];
            g.DrawString(FormatMoney(item.BookingRevenue), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[4];
            g.DrawString(FormatMoney(item.TotalRevenue), fontVal, new XSolidBrush(XColor.FromArgb(26, 37, 48)), new XPoint(curX + 5, y + 13));
        });

        currentY += 30;

        // 5. Top Users Table
        if (currentY + 150 > PageHeight - Margin - 20)
        {
            page = document.AddPage();
            gfx = XGraphics.FromPdfPage(page);
            currentY = Margin;
        }

        gfx.DrawString("2. Top 5 khách hàng chi tiêu nhiều nhất", fontSecTitle, XBrushes.Black, new XPoint(Margin, currentY));
        currentY += 15;

        string[] headersUsers = { "Mã khách hàng (ID)", "Số điện thoại", "Họ và tên", "Tổng chi tiêu sạc + booking" };
        double[] widthsUsers = { 150, 100, 150, 115 }; // Sum = 515

        DrawTable(document, ref page, ref gfx, ref currentY, headersUsers, widthsUsers, data.TopUsers, (item, g, y, w) =>
        {
            var fontVal = new XFont("Arial", 8, XFontStyleEx.Regular);
            double curX = Margin;
            
            g.DrawString(item.UserId.ToString(), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[0];
            g.DrawString(item.UserPhone ?? "-", fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[1];
            g.DrawString(TruncateText(item.UserFullName ?? "-", 25), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[2];
            g.DrawString(FormatMoney(item.TotalSpent), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
        });

        // 6. Complete and add page numbers/footers
        AddPageNumbersAndFooter(document);

        return SaveDocumentToBytes(document);
    }

    public static byte[] GeneratePricingPdf(DynamicPricingAnalyticsResponse data, IReadOnlyList<PricingCalculationLogDto> logs)
    {
        var document = new PdfDocument();
        document.Info.Title = "Báo cáo giá động";
        
        var page = document.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double currentY = Margin;

        // 1. Draw Title
        DrawHeaderTitle(gfx, ref currentY, "BÁO CÁO THỐNG KÊ GIÁ ĐỘNG");

        // 2. Draw Filter Range Info
        DrawFilterRange(gfx, ref currentY, data.Range);

        // 3. Draw Summary Metric Cards
        gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(248, 249, 250)), Margin, currentY, ContentWidth, 80);
        gfx.DrawRectangle(new XPen(XColor.FromArgb(222, 226, 230), 0.8), Margin, currentY, ContentWidth, 80);

        var fontCardTitle = new XFont("Arial", 9, XFontStyleEx.Regular);
        var fontCardVal = new XFont("Arial", 12, XFontStyleEx.Bold);
        var brushText = new XSolidBrush(XColor.FromArgb(52, 73, 94));

        // Column 1: Total Calculations
        gfx.DrawString("Tổng lượt tính toán", fontCardTitle, brushText, new XPoint(Margin + 15, currentY + 25));
        gfx.DrawString(FormatNumber(data.Summary.TotalCalculations), fontCardVal, XBrushes.Black, new XPoint(Margin + 15, currentY + 45));

        // Column 2: Avg Base Price
        gfx.DrawString("Giá cơ bản trung bình", fontCardTitle, brushText, new XPoint(Margin + 145, currentY + 25));
        gfx.DrawString(FormatMoney(data.Summary.AvgBasePrice), fontCardVal, XBrushes.Black, new XPoint(Margin + 145, currentY + 45));

        // Column 3: Avg Final Price
        gfx.DrawString("Giá thực tế trung bình", fontCardTitle, brushText, new XPoint(Margin + 285, currentY + 25));
        gfx.DrawString(FormatMoney(data.Summary.AvgFinalPrice), fontCardVal, XBrushes.Black, new XPoint(Margin + 285, currentY + 45));

        // Column 4: Occupancy Rate
        gfx.DrawString("Hệ số lấp đầy TB", fontCardTitle, brushText, new XPoint(Margin + 415, currentY + 25));
        gfx.DrawString(FormatPercent(data.Summary.AvgOccupancyRate * 100m), fontCardVal, XBrushes.Black, new XPoint(Margin + 415, currentY + 45));

        currentY += 105;

        // 4. Log Details Table
        var fontSecTitle = new XFont("Arial", 11, XFontStyleEx.Bold);
        gfx.DrawString("Chi tiết lịch sử tính giá động", fontSecTitle, XBrushes.Black, new XPoint(Margin, currentY));
        currentY += 15;

        string[] headers = { "Thời gian", "Trạm sạc", "Trụ", "Giá gốc", "Hệ số nhân áp dụng", "Giá thực tế" };
        double[] widths = { 85, 120, 50, 60, 140, 60 }; // Sum = 515

        DrawTable(document, ref page, ref gfx, ref currentY, headers, widths, logs, (item, g, y, w) =>
        {
            var fontVal = new XFont("Arial", 8, XFontStyleEx.Regular);
            double curX = Margin;
            
            g.DrawString(item.CalculatedAt.ToString("yyyy-MM-dd HH:mm"), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[0];
            g.DrawString(TruncateText(item.StationName, 22), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[1];
            g.DrawString(item.ChargerCode, fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[2];
            g.DrawString(FormatMoney(item.BasePricePerKwh), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[3];
            g.DrawString($"T: {item.TimeMultiplier}x, O: {item.OccupancyMultiplier}x, H: {item.HolidayMultiplier}x", fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[4];
            g.DrawString(FormatMoney(item.FinalPricePerKwh), fontVal, new XSolidBrush(XColor.FromArgb(26, 37, 48)), new XPoint(curX + 5, y + 13));
        });

        // 5. Complete
        AddPageNumbersAndFooter(document);

        return SaveDocumentToBytes(document);
    }

    public static byte[] GenerateNotificationsPdf(NotificationAnalyticsResponse data, IReadOnlyList<NotificationLogDto> logs)
    {
        var document = new PdfDocument();
        document.Info.Title = "Báo cáo thông báo";
        
        var page = document.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double currentY = Margin;

        // 1. Draw Title
        DrawHeaderTitle(gfx, ref currentY, "BÁO CÁO THỐNG KÊ THÔNG BÁO");

        // 2. Draw Filter Info
        DrawFilterRange(gfx, ref currentY, data.Range);

        // 3. Draw Summary Metric Cards
        gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(248, 249, 250)), Margin, currentY, ContentWidth, 80);
        gfx.DrawRectangle(new XPen(XColor.FromArgb(222, 226, 230), 0.8), Margin, currentY, ContentWidth, 80);

        var fontCardTitle = new XFont("Arial", 9, XFontStyleEx.Regular);
        var fontCardVal = new XFont("Arial", 12, XFontStyleEx.Bold);
        var brushText = new XSolidBrush(XColor.FromArgb(52, 73, 94));

        // Column 1: Total
        gfx.DrawString("Tổng thông báo", fontCardTitle, brushText, new XPoint(Margin + 15, currentY + 25));
        gfx.DrawString(FormatNumber(data.Summary.TotalNotifications), fontCardVal, XBrushes.Black, new XPoint(Margin + 15, currentY + 45));

        // Column 2: Sent
        gfx.DrawString("Đã gửi thành công", fontCardTitle, brushText, new XPoint(Margin + 145, currentY + 25));
        gfx.DrawString(FormatNumber(data.Summary.SentCount), fontCardVal, XBrushes.Black, new XPoint(Margin + 145, currentY + 45));

        // Column 3: Read
        gfx.DrawString("Đã đọc", fontCardTitle, brushText, new XPoint(Margin + 285, currentY + 25));
        gfx.DrawString(FormatNumber(data.Summary.ReadCount), fontCardVal, XBrushes.Black, new XPoint(Margin + 285, currentY + 45));

        // Column 4: Read Rate
        gfx.DrawString("Tỷ lệ xem thông báo", fontCardTitle, brushText, new XPoint(Margin + 400, currentY + 25));
        gfx.DrawString(FormatPercent(data.Summary.ReadRate), fontCardVal, XBrushes.Black, new XPoint(Margin + 400, currentY + 45));

        currentY += 105;

        // 4. Log Details Table
        var fontSecTitle = new XFont("Arial", 11, XFontStyleEx.Bold);
        gfx.DrawString("Lịch sử gửi và đọc thông báo", fontSecTitle, XBrushes.Black, new XPoint(Margin, currentY));
        currentY += 15;

        string[] headers = { "Ngày tạo", "Người nhận", "Tiêu đề", "Nội dung", "Loại", "Trạng thái" };
        double[] widths = { 85, 110, 100, 120, 50, 50 }; // Sum = 515

        DrawTable(document, ref page, ref gfx, ref currentY, headers, widths, logs, (item, g, y, w) =>
        {
            var fontVal = new XFont("Arial", 8, XFontStyleEx.Regular);
            double curX = Margin;
            
            g.DrawString(item.CreatedAt.ToString("yyyy-MM-dd HH:mm"), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[0];
            
            var userSingleLine = string.IsNullOrEmpty(item.UserPhone) ? "-" : $"{item.UserPhone} ({TruncateText(item.UserFullName ?? "", 8)})";
            g.DrawString(TruncateText(userSingleLine, 22), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[1];
            
            g.DrawString(TruncateText(item.Title, 18), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[2];
            
            g.DrawString(TruncateText(item.Body, 24), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[3];
            
            g.DrawString(item.Type, fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[4];
            
            var statusText = item.IsRead ? "Đã đọc" : (item.IsSent ? "Đã gửi" : "Chờ");
            g.DrawString(statusText, fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
        });

        // 5. Complete
        AddPageNumbersAndFooter(document);

        return SaveDocumentToBytes(document);
    }

    public static byte[] GenerateStationsPdf(StationPerformanceResponse data)
    {
        var document = new PdfDocument();
        document.Info.Title = "Báo cáo hiệu suất trạm";
        
        var page = document.AddPage();
        var gfx = XGraphics.FromPdfPage(page);
        double currentY = Margin;

        // 1. Draw Title
        DrawHeaderTitle(gfx, ref currentY, "BÁO CÁO HIỆU SUẤT TRẠM SẠC");

        // 2. Draw Filter Range Info
        DrawFilterRange(gfx, ref currentY, data.Range);

        // 3. Draw Summary Metric Cards
        gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(248, 249, 250)), Margin, currentY, ContentWidth, 80);
        gfx.DrawRectangle(new XPen(XColor.FromArgb(222, 226, 230), 0.8), Margin, currentY, ContentWidth, 80);

        var fontCardTitle = new XFont("Arial", 9, XFontStyleEx.Regular);
        var fontCardVal = new XFont("Arial", 12, XFontStyleEx.Bold);
        var brushText = new XSolidBrush(XColor.FromArgb(52, 73, 94));

        // Column 1: Total Stations
        gfx.DrawString("Tổng số trạm sạc", fontCardTitle, brushText, new XPoint(Margin + 15, currentY + 25));
        gfx.DrawString(FormatNumber(data.Items.Count), fontCardVal, XBrushes.Black, new XPoint(Margin + 15, currentY + 45));

        // Column 2: Total Sessions
        gfx.DrawString("Tổng lượt sạc sạc", fontCardTitle, brushText, new XPoint(Margin + 180, currentY + 25));
        gfx.DrawString(FormatNumber(data.Items.Sum(x => x.TotalSessions)), fontCardVal, XBrushes.Black, new XPoint(Margin + 180, currentY + 45));

        // Column 3: Total Revenue
        gfx.DrawString("Tổng doanh thu sạc", fontCardTitle, brushText, new XPoint(Margin + 350, currentY + 25));
        gfx.DrawString(FormatMoney(data.Items.Sum(x => x.NetRevenue)), fontCardVal, XBrushes.Black, new XPoint(Margin + 350, currentY + 45));

        currentY += 105;

        // 4. Details Table
        var fontSecTitle = new XFont("Arial", 11, XFontStyleEx.Bold);
        gfx.DrawString("Chi tiết vận hành từng trạm sạc", fontSecTitle, XBrushes.Black, new XPoint(Margin, currentY));
        currentY += 15;

        string[] headers = { "Tên trạm sạc", "Trụ sạc", "Lượt sạc", "Năng lượng", "Doanh thu sạc", "Hiệu suất" };
        double[] widths = { 165, 55, 60, 75, 90, 70 }; // Sum = 515

        DrawTable(document, ref page, ref gfx, ref currentY, headers, widths, data.Items, (item, g, y, w) =>
        {
            var fontVal = new XFont("Arial", 8, XFontStyleEx.Regular);
            double curX = Margin;
            
            g.DrawString(TruncateText(item.StationName, 26), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[0];
            g.DrawString($"{item.TotalChargers} trụ", fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[1];
            g.DrawString($"{item.CompletedSessions}/{item.TotalSessions}", fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[2];
            g.DrawString($"{item.TotalEnergyKwh:N1} kWh", fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[3];
            g.DrawString(FormatMoney(item.NetRevenue), fontVal, XBrushes.Black, new XPoint(curX + 5, y + 13));
            curX += w[4];
            g.DrawString(FormatPercent(item.UtilizationRate), fontVal, new XSolidBrush(XColor.FromArgb(26, 37, 48)), new XPoint(curX + 5, y + 13));
        });

        // 5. Complete
        AddPageNumbersAndFooter(document);

        return SaveDocumentToBytes(document);
    }

    private static void DrawHeaderTitle(XGraphics gfx, ref double y, string title)
    {
        var fontTitle = new XFont("Arial", 16, XFontStyleEx.Bold);
        gfx.DrawString(title, fontTitle, new XSolidBrush(XColor.FromArgb(26, 37, 48)), new XPoint(Margin, y + 20));
        y += 35;
    }

    private static void DrawFilterRange(XGraphics gfx, ref double y, AnalyticsRangeDto range)
    {
        var font = new XFont("Arial", 9, XFontStyleEx.Italic);
        var dateStr = $"Từ ngày: {range.FromDate:dd/MM/yyyy HH:mm} - Đến ngày: {range.ToDate:dd/MM/yyyy HH:mm} (Nhóm: {range.GroupBy.ToUpper()})";
        gfx.DrawString(dateStr, font, XBrushes.DarkGray, new XPoint(Margin, y));
        
        y += 20;
    }

    private static void DrawTableHeader(XGraphics gfx, double y, string[] headers, double[] widths)
    {
        var font = new XFont("Arial", 8, XFontStyleEx.Bold);
        var brushBg = new XSolidBrush(XColor.FromArgb(26, 37, 48));
        gfx.DrawRectangle(brushBg, Margin, y, ContentWidth, 20);

        double curX = Margin;
        for (int i = 0; i < headers.Length; i++)
        {
            gfx.DrawString(headers[i], font, XBrushes.White, new XPoint(curX + 5, y + 13));
            curX += widths[i];
        }
    }

    private static void DrawTable<T>(
        PdfDocument document,
        ref PdfPage currentPage,
        ref XGraphics gfx,
        ref double currentY,
        string[] headers,
        double[] columnWidths,
        IReadOnlyList<T> items,
        Action<T, XGraphics, double, double[]> drawRowAction)
    {
        if (currentY + 25 > PageHeight - Margin - 30)
        {
            currentPage = document.AddPage();
            gfx = XGraphics.FromPdfPage(currentPage);
            currentY = Margin;
        }

        DrawTableHeader(gfx, currentY, headers, columnWidths);
        currentY += 20;

        bool alternating = false;
        foreach (var item in items)
        {
            if (currentY + 20 > PageHeight - Margin - 30)
            {
                currentPage = document.AddPage();
                gfx = XGraphics.FromPdfPage(currentPage);
                currentY = Margin;
                DrawTableHeader(gfx, currentY, headers, columnWidths);
                currentY += 20;
            }

            if (alternating)
            {
                gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(245, 247, 250)), Margin, currentY, ContentWidth, 20);
            }
            gfx.DrawRectangle(new XPen(XColor.FromArgb(233, 236, 239), 0.5), Margin, currentY, ContentWidth, 20);

            drawRowAction(item, gfx, currentY, columnWidths);
            currentY += 20;
            alternating = !alternating;
        }
    }

    private static void AddPageNumbersAndFooter(PdfDocument document)
    {
        var totalPages = document.Pages.Count;
        var fontFooter = new XFont("Arial", 8, XFontStyleEx.Regular);
        var pen = new XPen(XColors.LightGray, 0.5);
        var reportDate = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

        for (int i = 0; i < totalPages; i++)
        {
            var page = document.Pages[i];
            var gfx = XGraphics.FromPdfPage(page);
            
            gfx.DrawLine(pen, Margin, PageHeight - Margin, PageWidth - Margin, PageHeight - Margin);
            gfx.DrawString($"Thời gian xuất: {reportDate} | Hệ thống quản lý trạm sạc", fontFooter, XBrushes.DarkGray, new XPoint(Margin, PageHeight - Margin + 14));
            gfx.DrawString($"Trang {i + 1} / {totalPages}", fontFooter, XBrushes.DarkGray, new XPoint(PageWidth - Margin - 60, PageHeight - Margin + 14));
        }
    }

    private static byte[] SaveDocumentToBytes(PdfDocument document)
    {
        using var stream = new MemoryStream();
        document.Save(stream);
        return stream.ToArray();
    }

    private static string TruncateText(string val, int maxLen)
    {
        if (string.IsNullOrEmpty(val)) return "";
        if (val.Length > maxLen)
        {
            return val.Substring(0, maxLen - 3) + "...";
        }
        return val;
    }

    private static string FormatMoney(decimal value) => value.ToString("#,##0") + "đ";
    private static string FormatNumber(long value) => value.ToString("#,##0");
    private static string FormatPercent(decimal value) => value.ToString("0.##") + "%";
}
