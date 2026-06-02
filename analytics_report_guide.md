# Báo Cáo Phân Tích Hệ Thống Đo Lường & Báo Cáo Thống Kê (Analytics)

Tài liệu này tổng hợp chi tiết cấu trúc hoạt động của Module **Analytics (Báo cáo Thống kê)** dựa trên mã nguồn nghiệp vụ tại [AnalyticsService](file:///d:/LENOVO/Documents/DoAnTotNghiep/src/BackendApi/backend/src/Backend.Application/Services/AnalyticsService.cs) và [AnalyticsRepository](file:///d:/LENOVO/Documents/DoAnTotNghiep/src/BackendApi/backend/src/Backend.Infrastructure/Repositories/AnalyticsRepository.cs). Tài liệu làm rõ từng mục báo cáo, chỉ số phân tích, thuật toán tính toán và dữ liệu nguồn đi kèm để bạn đưa vào báo cáo đồ án / tài liệu kỹ thuật.

---

## 📌 Bộ Lọc Dữ Liệu Đầu Vào Chung (AnalyticsFilterRequest)

Hầu hết các API báo cáo đều chấp nhận một bộ lọc chung nhằm cá nhân hoá thông tin theo nhu cầu của quản trị viên:
*   `FromDate` / `ToDate`: Khoảng thời gian bắt đầu và kết thúc thống kê (nếu để trống, hệ thống mặc định lấy từ ngày 1 của tháng hiện tại đến thời điểm hiện tại).
*   `GroupBy`: Nhóm dữ liệu theo chu kỳ thời gian: `day` (ngày), `week` (tuần), `month` (tháng), hoặc `quarter` (quý).
*   `StationId`: Lọc dữ liệu theo một Trạm sạc cụ thể.
*   `ChargerId`: Lọc dữ liệu theo một Trụ sạc cụ thể.

---

## 1. Danh Sách Các Mục Báo Cáo & Chỉ Số Chi Tiết

Dưới đây là phân tích chi tiết cho 10 phần báo cáo thống kê mà hệ thống đang hỗ trợ:

### 📊 1.1. Tổng Quan Dashboard (Dashboard Overview)
*   **Mục tiêu**: Cung cấp cái nhìn toàn cảnh về hiệu quả tài chính, kỹ thuật vận hành và tương tác người dùng của toàn hệ thống trong khoảng thời gian lọc.
*   **Các chỉ số đo lường**:
    *   `NetChargingRevenue` (Doanh thu thuần): Tổng số tiền thực thu từ sạc (sau khi trừ khuyến mãi) của các hóa đơn đã thanh toán (`InvoiceStatus.PAID`).
    *   `GrossChargingRevenue` (Doanh thu gốc): Tổng số tiền trước khuyến mãi của các hóa đơn đã thanh toán.
    *   `TotalDiscountAmount` (Tổng giảm giá): Tổng số tiền khuyến mãi đã áp dụng.
    *   `TotalWalletTopup` (Tổng tiền nạp ví): Tổng dòng tiền người dùng nạp vào ví thành công.
    *   `TotalUnpaidAmount` & `UnpaidInvoiceCount`: Tổng số tiền chưa thu và số lượng hóa đơn sạc còn treo nợ (`InvoiceStatus.UNPAID`).
    *   `TotalSessions` / `CompletedSessions` / `FailedSessions` / `RunningSessions`: Thống kê số lượng phiên sạc theo trạng thái và tỷ lệ sạc thành công (`SessionSuccessRate`).
    *   `TotalEnergyKwh`: Tổng sản lượng điện năng đã sạc (kWh).
    *   `AvgChargingMinutes`: Thời gian sạc trung bình của một phiên (phút).
    *   `SuccessfulBookings` / `CancelledBookings` & `BookingRevenue`: Thống kê số lượng đặt chỗ thành công/bị hủy và tổng phí giữ chỗ thu được.
    *   `NewUsers`: Số lượng người dùng đăng ký mới.
    *   `IssuedVouchers` & `UsedVouchers`: Số lượng voucher đã phát hành và số lượng voucher đã được sử dụng.
*   **Dữ liệu nguồn**: Bảng `charging_sessions`, `invoices`, `payment_transactions`, `bookings`, `users`, `user_vouchers`.

---

### 📈 1.2. Xu Hướng Doanh Thu (Revenue Trend)
*   **Mục tiêu**: Thống kê sự biến động của dòng tiền theo chu kỳ thời gian dưới dạng biểu đồ đường (Line Chart).
*   **Các chỉ số đo lường**:
    *   Doanh thu trước khuyến mãi (Gross Revenue)
    *   Giảm giá khuyến mãi (Discount Amount)
    *   Doanh thu thuần (Net Revenue)
    *   Số lượng hóa đơn đã thanh toán (Paid Invoice Count)
    *   Giá trị hóa đơn trung bình (Avg Invoice Value)
*   **Dữ liệu nguồn**: Bảng `invoices` kết hợp `charging_sessions`.

---

### 💳 1.3. Xu Hướng Nạp Ví (Wallet Topups)
*   **Mục tiêu**: Thống kê dòng tiền nạp vào hệ thống để phân tích hành vi nạp ví và chuẩn bị dòng tiền.
*   **Các chỉ số đo lường**:
    *   Tổng số tiền nạp ví (Topup Amount).
    *   Số lượt nạp ví thành công (Topup Count).
*   **Dữ liệu nguồn**: Bảng `payment_transactions` (với `Type = PaymentType.TOPUP` và `Status = PaymentStatus.SUCCESS`).

---

### ⛽ 1.4. Hiệu Suất Trạm Sạc (Station Performance)
*   **Mục tiêu**: Đánh giá hiệu quả kinh doanh và xếp hạng các Trạm sạc (Station) và Trụ sạc (Charger) để lên kế hoạch bảo trì hoặc mở rộng.
*   **Các chỉ số đo lường**:
    *   *Mức độ trụ sạc*: Số phiên sạc, số phiên hoàn thành, điện năng tiêu thụ (kWh), doanh thu thuần mang lại, thời gian sạc trung bình, và hiệu suất sử dụng (`UtilizationRate`).
    *   *Mức độ trạm sạc*: Tổng số trụ sạc, tổng số phiên sạc, lượng điện sạc, doanh thu, thời gian sạc trung bình của trạm, hiệu suất sử dụng trung bình của trạm và danh sách xếp hạng hiệu suất các trụ sạc thuộc trạm đó.
*   **Dữ liệu nguồn**: Bảng `chargers`, `stations`, `charging_sessions`, `invoices`.

---

### ⏱️ 1.5. Hiệu Suất Sử Dụng Trụ Sạc (Charger Utilization)
*   **Mục tiêu**: Tính toán xem trụ sạc thực sự hoạt động trong bao nhiêu % thời gian của chu kỳ để đánh giá mức độ lãng phí công suất.
*   **Công thức tính toán**:
    *   `PeriodSeconds` (Tổng số giây của kỳ báo cáo) = `ToDateTime - FromDateTime` (tính bằng giây).
    *   `ActiveSeconds` (Số giây thực sạc): Được tính bằng tổng số giây mà các phiên sạc của trụ sạc đó gối lên (overlap) khoảng thời gian của kỳ báo cáo.
    *   `UtilizationRate` (Tỷ lệ sử dụng) = `(ActiveSeconds / PeriodSeconds) * 100` (làm tròn 2 chữ số thập phân).
*   **Dữ liệu nguồn**: Bảng `chargers`, `charging_sessions` (với trạng thái `RUNNING` hoặc `COMPLETE`).

---

### 📅 1.6. Phân Tích Đặt Chỗ (Booking Analytics)
*   **Mục tiêu**: Theo dõi thói quen đặt chỗ giữ trụ trước của người dùng.
*   **Các chỉ số đo lường**:
    *   Tổng số lượt đặt chỗ.
    *   Số lượt đặt chỗ thành công (đã check-in sạc).
    *   Số lượt chờ (Pending).
    *   Số lượt bị hủy/hết hạn (Cancelled).
    *   Tổng doanh thu từ phí đặt chỗ giữ trụ (`BookingFee`).
*   **Dữ liệu nguồn**: Bảng `bookings` liên kết `chargers`.

---

### ⚙️ 1.7. Chuỗi Thời Gian Vận Hành (Operational Time Series)
*   **Mục tiêu**: Cung cấp dữ liệu vận hành kỹ thuật kết hợp tài chính qua thời gian (phục vụ vẽ biểu đồ đa trục).
*   **Các chỉ số đo lường**:
    *   Tổng phiên sạc.
    *   Phiên sạc thành công.
    *   Tổng sản lượng điện sạc (kWh).
    *   Doanh thu thuần và số tiền giảm giá.
*   **Dữ liệu nguồn**: Bảng `charging_sessions`, `invoices`.

---

### 👥 1.8. Tăng Trưởng Người Dùng (User Growth)
*   **Mục tiêu**: Theo dõi hiệu quả truyền thông, tốc độ thu hút khách hàng mới sử dụng dịch vụ.
*   **Các chỉ số đo lường**:
    *   Số lượng người dùng mới được tạo theo chu kỳ ngày/tuần/tháng/quý.
*   **Dữ liệu nguồn**: Bảng `users`.

---

### 🏅 1.9. Cơ Cấu Hạng Thành Viên (Membership Distribution)
*   **Mục tiêu**: Xem cấu trúc phân bổ khách hàng theo các hạng thành viên nhằm đưa ra các chính sách khuyến mãi và chăm sóc phù hợp.
*   **Các chỉ số đo lường**:
    *   Số lượng thành viên ở mỗi hạng (Bronze, Silver, Gold, Platinum).
    *   Tỷ lệ phần trăm phân bổ tương ứng.
*   **Dữ liệu nguồn**: Bảng `membership_tiers`, `user_memberships`.

---

### 🎟️ 1.10. Hiệu Quả Khuyến Mãi (Voucher Performance)
*   **Mục tiêu**: Đánh giá xem chương trình khuyến mãi nào thu hút người dùng nhất và chi phí thực tế bỏ ra.
*   **Các chỉ số đo lường**:
    *   Số lượng voucher đã phát hành (Issued).
    *   Số lượng voucher đã sử dụng (Used) để thanh toán.
    *   Số lượng voucher chưa dùng (Available) và đã hết hạn (Expired).
    *   Tỷ lệ chuyển đổi sử dụng: `RedemptionRate = (Used / Issued) * 100`.
    *   Tổng chi phí hệ thống giảm trừ cho người dùng (`TotalDiscountCost`).
*   **Dữ liệu nguồn**: Bảng `voucher_templates`, `user_vouchers`, `invoices` (liên kết qua `UserVoucherId`).

---

### 🎟️ 1.11. Báo Cáo Tổng Hợp Doanh Thu (Revenue Summary)
*   **Mục tiêu**: Cung cấp báo cáo tài chính tổng hợp từ tất cả các nguồn tiền (sạc điện, đặt chỗ trước, nạp ví) và danh sách xếp hạng khách hàng, trạm sạc.
*   **Các chỉ số đo lường**:
    *   Tổng doanh thu thuần sạc, doanh thu gốc và số tiền giảm giá.
    *   Doanh thu từ phí giữ chỗ (`BookingFee`).
    *   Tổng dòng tiền nạp ví (`TopupAmount`).
    *   Phân bổ doanh thu theo từng Trạm sạc (Doanh thu sạc + Phí đặt chỗ).
    *   Danh sách Top 5 khách hàng chi tiêu nhiều nhất hệ thống.
*   **Dữ liệu nguồn**: Bảng `invoices`, `bookings`, `payment_transactions`, `stations`, `users`.

---

### ⚡ 1.12. Phân Tích Giá Động (Dynamic Pricing Analytics)
*   **Mục tiêu**: Theo dõi và đánh giá hiệu quả của thuật toán giá động (áp dụng các hệ số nhân thời gian, ngày lễ, và tỷ lệ lấp đầy).
*   **Các chỉ số đo lường**:
    *   Tổng lượt tính toán giá động trong kỳ.
    *   Giá cơ bản trung bình và Giá thực tế trung bình.
    *   Hệ số nhân trung bình theo thời gian, ngày lễ, tỷ lệ lấp đầy.
    *   Số lần hệ số nhân thực sự được kích hoạt (> 1.0).
    *   Bảng thống kê giá động theo từng Trạm sạc và biểu đồ so sánh xu hướng giá cơ bản vs giá thực tế qua thời gian.
*   **Dữ liệu nguồn**: Bảng `pricing_calculation_logs`, `stations`.

---

### 🔔 1.13. Phân Tích Thông Báo (Notification Analytics)
*   **Mục tiêu**: Đo lường hiệu quả truyền thông và tương tác của người dùng qua hệ thống thông báo đẩy (push/in-app notification).
*   **Các chỉ số đo lường**:
    *   Tổng số thông báo được tạo, số lượng đã gửi thành công, số lượng chờ gửi.
    *   Số lượng thông báo đã đọc, chưa đọc và tỷ lệ xem thông báo (`ReadRate`).
    *   Phân bổ số lượng và tỷ lệ xem theo từng loại thông báo (SYSTEM, PROMOTION, SESSION, PAYMENT, ALERT, BOOKING, USER).
    *   Biểu đồ xu hướng số lượng thông báo được gửi đi theo thời gian.
*   **Dữ liệu nguồn**: Bảng `notifications`, `users`.

---

### 📤 1.14. Xuất Báo Cáo CSV & PDF (CSV & PDF Report Export)
*   **Mục tiêu**: Cho phép admin tải xuống dữ liệu báo cáo thống kê dưới dạng file để lưu trữ hoặc phân tích ngoại tuyến.
*   **Định dạng hỗ trợ**:
    *   **CSV**: File định dạng văn bản mã hoá UTF-8 có chứa ký tự BOM để Excel hiển thị tiếng Việt chính xác.
    *   **PDF**: File tài liệu được thiết kế chuyên nghiệp (sử dụng thư viện PDFsharp), có trang trí màu sắc, kẻ bảng, tự động ngắt trang và đánh số trang.
*   **Các loại báo cáo xuất**: Doanh thu xu hướng (`revenue`), doanh thu tổng hợp (`revenue_summary`), giá động (`pricing`), thông báo (`notifications`), hiệu suất trạm (`stations`).

---

## 2. Tóm Tắt Luồng Xử Lý Dữ Liệu (Data Flow)

Để dễ hình dung cách dữ liệu được tổng hợp từ CSDL Postgres lên thành các báo cáo hiển thị trên CMS Admin:

```mermaid
flowchart TD
    Db[(Postgres Database)]
    
    subgraph Data Sources [Dữ liệu nguồn]
        Db --> Sessions[charging_sessions]
        Db --> Invoices[invoices]
        Db --> Bookings[bookings]
        Db --> Payments[payment_transactions]
        Db --> Users[users]
        Db --> Vouchers[user_vouchers]
        Db --> PricingLogs[pricing_calculation_logs]
        Db --> Notifications[notifications]
    end

    subgraph Repository [Tầng Repository: AnalyticsRepository]
        NormalizeFilter[1. Chuẩn hóa filter: Khoảng thời gian & Chu kỳ nhóm]
        NormalizeFilter --> FetchRows[2. Truy vấn tối ưu AsNoTracking]
        Sessions --> FetchRows
        Invoices --> FetchRows
        Bookings --> FetchRows
        Payments --> FetchRows
        PricingLogs --> FetchRows
        Notifications --> FetchRows
        
        FetchRows --> Calculation[3. Thực hiện tính toán gộp nhóm GroupBy & Tính hiệu suất và làm tròn]
    end

    subgraph Service [Tầng Service: AnalyticsService]
        Calculation --> DtoWrapping[Bọc dữ liệu vào DTO Response thích hợp]
    end

    subgraph Client [CMS Portal - Frontend]
        DtoWrapping --> API[API Endpoints: /api/v1/admin/analytics]
        API --> Charts[Hiển thị: Biểu đồ đường, Biểu đồ cột, Biểu đồ tròn, Bảng hiệu suất]
    end
```

---

## 3. Danh Sách Các API Endpoint Cho CMS Update

Quản trị viên / Lập trình viên CMS Frontend có thể tích hợp các API mới sau đây:

### 3.1. API Lấy Dữ Liệu Báo Cáo
*   **Doanh thu tổng hợp**: `GET /api/v1/admin/analytics/financial/revenue-summary`
    *   *Query Params*: `fromDate`, `toDate`, `groupBy`, `stationId`, `chargerId`
    *   *Trả về*: Thống kê doanh thu, phân bổ theo trạm sạc, top 5 user spending, biểu đồ xu hướng.
*   **Phân tích giá động**: `GET /api/v1/admin/analytics/pricing`
    *   *Query Params*: `fromDate`, `toDate`, `groupBy`, `stationId`, `chargerId`
    *   *Trả về*: Chỉ số trung bình giá, tỷ lệ lấp đầy, số lượt áp dụng multiplier, phân bổ trạm, biểu đồ xu hướng giá.
*   **Phân tích thông báo**: `GET /api/v1/admin/analytics/notifications`
    *   *Query Params*: `fromDate`, `toDate`, `groupBy`
    *   *Trả về*: Tỉ lệ đã xem, phân bổ theo loại thông báo, biểu đồ xu hướng số lượng.

### 3.2. API Xuất File Báo Cáo (CSV / PDF)
*   **Endpoint**: `GET /api/v1/admin/analytics/export`
*   **Tham số bắt buộc**:
    *   `reportType`: `revenue` | `revenue_summary` | `pricing` | `notifications` | `stations`
*   **Tham số tuỳ chọn**:
    *   `format`: `csv` | `pdf` (Mặc định nếu không truyền là `csv`)
    *   `fromDate` / `toDate` / `groupBy` / `stationId` / `chargerId` (Các bộ lọc đồng bộ)
*   **Cách tích hợp tải file**: CMS gọi trực tiếp link này với thẻ `<a href="..." download>` hoặc fetch lấy blob rồi tạo Object URL để người dùng tải về máy.

### 3.3. Định Dạng JSON & Quy Tắc Đặt Tên Trường (Naming Conventions)
Tất cả các API được cấu hình mặc định trả về định dạng **camelCase** (ký tự đầu tiên viết thường) cho mọi trường dữ liệu dựa trên việc tự động chuyển đổi từ các PascalCase DTOs trong C#. 
Dữ liệu phản hồi luôn được bọc trong cấu trúc chuẩn `ApiResponse<T>`:
```json
{
  "success": true,
  "message": null,
  "errorCode": null,
  "data": { ... }
}
```

---

## 4. Chi Tiết Cấu Trúc Payload / Response JSON Từ Các Endpoint

Dưới đây là mô tả chi tiết và ví dụ thực tế cho phần dữ liệu nằm trong trường `"data"` của từng API:

### 4.1. Dashboard Tổng Quan (GET /api/v1/admin/analytics/dashboard)
```json
{
  "range": {
    "fromDate": "2026-06-01T00:00:00Z",
    "toDate": "2026-06-03T02:00:00Z",
    "groupBy": "day",
    "stationId": null,
    "chargerId": null
  },
  "summary": {
    "netChargingRevenue": 15000000.0,
    "grossChargingRevenue": 16500000.0,
    "totalDiscountAmount": 1500000.0,
    "totalWalletTopup": 20000000.0,
    "totalUnpaidAmount": 500000.0,
    "unpaidInvoiceCount": 2,
    "totalSessions": 120,
    "completedSessions": 115,
    "failedSessions": 3,
    "runningSessions": 2,
    "sessionSuccessRate": 95.83,
    "totalEnergyKwh": 4800.5,
    "avgChargingMinutes": 45.2,
    "successfulBookings": 50,
    "timeoutOrCancelledBookings": 5,
    "bookingRevenue": 1500000.0,
    "newUsers": 35,
    "issuedVouchers": 150,
    "usedVouchers": 45
  }
}
```

### 4.2. Biểu Đồ Đường Xu Hướng - Doanh Thu / Nạp Ví / User (GET .../revenue-trend, .../wallet-topups, .../user-growth)
```json
{
  "chartType": "line",
  "groupBy": "day",
  "series": [
    {
      "key": "netRevenue",
      "label": "Doanh thu thuần",
      "unit": "VND",
      "data": [
        {
          "period": "2026-06-01T00:00:00Z",
          "value": 5000000.0
        },
        {
          "period": "2026-06-02T00:00:00Z",
          "value": 6500000.0
        }
      ]
    }
  ]
}
```

### 4.3. Báo Cáo Tổng Hợp Doanh Thu (GET /api/v1/admin/analytics/financial/revenue-summary)
```json
{
  "range": {
    "fromDate": "2026-06-01T00:00:00Z",
    "toDate": "2026-06-03T02:00:00Z",
    "groupBy": "day",
    "stationId": null,
    "chargerId": null
  },
  "totalChargingGrossRevenue": 16500000.0,
  "totalChargingDiscount": 1500000.0,
  "totalChargingNetRevenue": 15000000.0,
  "totalBookingRevenue": 1500000.0,
  "totalTopupAmount": 20000000.0,
  "paidInvoiceCount": 115,
  "topupCount": 40,
  "stationRevenues": [
    {
      "stationId": "d3b07384-d113-4956-be60-d3a9bb7e735e",
      "stationName": "Trạm Sạc Quận 1",
      "chargingGrossRevenue": 11500000.0,
      "chargingDiscount": 1000000.0,
      "chargingNetRevenue": 10500000.0,
      "bookingRevenue": 900000.0,
      "totalRevenue": 11400000.0
    }
  ],
  "topUsers": [
    {
      "userId": "e8a7c88b-215c-4ba8-9fe3-c8a7bb7d73be",
      "userPhone": "0987654321",
      "userFullName": "Nguyễn Văn A",
      "totalSpent": 1250000.0
    }
  ],
  "combinedRevenueTrend": {
    "chartType": "line",
    "groupBy": "day",
    "series": [
      {
        "key": "totalRevenue",
        "label": "Tổng doanh thu",
        "unit": "VND",
        "data": [
          {
            "period": "2026-06-01T00:00:00Z",
            "value": 5000000.0
          }
        ]
      }
    ]
  }
}
```

### 4.4. Báo Cáo Giá Động (GET /api/v1/admin/analytics/pricing)
```json
{
  "range": {
    "fromDate": "2026-06-01T00:00:00Z",
    "toDate": "2026-06-03T02:00:00Z",
    "groupBy": "day",
    "stationId": null,
    "chargerId": null
  },
  "summary": {
    "totalCalculations": 350,
    "avgBasePrice": 3500.0,
    "avgFinalPrice": 3850.0,
    "avgTimeMultiplier": 1.05,
    "avgOccupancyMultiplier": 1.02,
    "avgHolidayMultiplier": 1.0,
    "avgOccupancyRate": 0.45,
    "appliedTimeMultiplierCount": 120,
    "appliedOccupancyMultiplierCount": 45,
    "appliedHolidayMultiplierCount": 0
  },
  "stationItems": [
    {
      "stationId": "d3b07384-d113-4956-be60-d3a9bb7e735e",
      "stationName": "Trạm Sạc Quận 1",
      "totalCalculations": 180,
      "avgBasePrice": 3500.0,
      "avgFinalPrice": 3950.0,
      "avgTimeMultiplier": 1.08,
      "avgOccupancyMultiplier": 1.05,
      "avgHolidayMultiplier": 1.0,
      "avgOccupancyRate": 0.52
    }
  ],
  "priceTrend": {
    "chartType": "line",
    "groupBy": "day",
    "series": [
      {
        "key": "finalPrice",
        "label": "Giá thực tế trung bình",
        "unit": "VND/kWh",
        "data": [
          {
            "period": "2026-06-01T00:00:00Z",
            "value": 3850.0
          }
        ]
      }
    ]
  }
}
```

### 4.5. Báo Cáo Thông Báo (GET /api/v1/admin/analytics/notifications)
```json
{
  "range": {
    "fromDate": "2026-06-01T00:00:00Z",
    "toDate": "2026-06-03T02:00:00Z",
    "groupBy": "day",
    "stationId": null,
    "chargerId": null
  },
  "summary": {
    "totalNotifications": 1250,
    "sentCount": 1230,
    "pendingCount": 20,
    "readCount": 850,
    "unreadCount": 400,
    "readRate": 69.11
  },
  "typeBreakdown": [
    {
      "type": "PROMOTION",
      "total": 500,
      "sent": 490,
      "read": 300,
      "readRate": 61.22
    },
    {
      "type": "SESSION",
      "total": 450,
      "sent": 450,
      "read": 420,
      "readRate": 93.33
    }
  ],
  "notificationVolumeTrend": {
    "chartType": "line",
    "groupBy": "day",
    "series": [
      {
        "key": "notificationCount",
        "label": "Số lượng thông báo tạo mới",
        "unit": "notification",
        "data": [
          {
            "period": "2026-06-01T00:00:00Z",
            "value": 620
          }
        ]
      }
    ]
  }
}
```

### 4.6. Báo Cáo Hiệu Suất Trạm Sạc (GET /api/v1/admin/analytics/operations/station-performance)
```json
{
  "range": {
    "fromDate": "2026-06-01T00:00:00Z",
    "toDate": "2026-06-03T02:00:00Z",
    "groupBy": "day",
    "stationId": null,
    "chargerId": null
  },
  "items": [
    {
      "stationId": "d3b07384-d113-4956-be60-d3a9bb7e735e",
      "stationName": "Trạm Sạc Quận 1",
      "totalChargers": 4,
      "totalSessions": 85,
      "completedSessions": 80,
      "totalEnergyKwh": 3400.2,
      "netRevenue": 10500000.0,
      "avgDurationMinutes": 44.5,
      "utilizationRate": 12.5,
      "chargers": [
        {
          "chargerId": "f7d73c88-e215-4ba8-9fe3-c8a7bb7d73be",
          "chargerCode": "CH-001",
          "displayName": "Trụ Sạc Nhanh 60kW",
          "status": "ONLINE",
          "totalSessions": 30,
          "completedSessions": 28,
          "totalEnergyKwh": 1200.5,
          "netRevenue": 3800000.0,
          "avgDurationMinutes": 42.0,
          "utilizationRate": 15.2
        }
      ]
    }
  ]
}
```

### 4.7. Hiệu Suất Sử Dụng Trụ Sạc (GET /api/v1/admin/analytics/operations/charger-utilization)
```json
{
  "range": {
    "fromDate": "2026-06-01T00:00:00Z",
    "toDate": "2026-06-03T02:00:00Z",
    "groupBy": "day",
    "stationId": null,
    "chargerId": null
  },
  "items": [
    {
      "stationId": "d3b07384-d113-4956-be60-d3a9bb7e735e",
      "stationName": "Trạm Sạc Quận 1",
      "chargerId": "f7d73c88-e215-4ba8-9fe3-c8a7bb7d73be",
      "chargerCode": "CH-001",
      "displayName": "Trụ Sạc Nhanh 60kW",
      "activeSeconds": 21600.0,
      "periodSeconds": 172800.0,
      "utilizationRate": 12.5
    }
  ]
}
```

### 4.8. Phân Tích Đặt Chỗ (GET /api/v1/admin/analytics/bookings)
```json
{
  "range": {
    "fromDate": "2026-06-01T00:00:00Z",
    "toDate": "2026-06-03T02:00:00Z",
    "groupBy": "day",
    "stationId": null,
    "chargerId": null
  },
  "items": [
    {
      "period": "2026-06-01T00:00:00Z",
      "totalBookings": 25,
      "successfulBookings": 20,
      "pendingBookings": 2,
      "timeoutOrCancelledBookings": 3,
      "totalBookingFee": 600000.0
    }
  ]
}
```

### 4.9. Cơ Cấu Hạng Thành Viên (GET /api/v1/admin/analytics/customers/membership-distribution)
```json
{
  "chartType": "pie",
  "title": "Phan bo hang thanh vien",
  "data": [
    {
      "key": "BRONZE",
      "label": "Đồng",
      "value": 150,
      "percentage": 50.0
    },
    {
      "key": "SILVER",
      "label": "Bạc",
      "value": 90,
      "percentage": 30.0
    },
    {
      "key": "GOLD",
      "label": "Vàng",
      "value": 45,
      "percentage": 15.0
    },
    {
      "key": "PLATINUM",
      "label": "Bạch Kim",
      "value": 15,
      "percentage": 5.0
    }
  ]
}
```

### 4.10. Hiệu Quả Khuyến Mãi (GET /api/v1/admin/analytics/marketing/voucher-performance)
```json
{
  "range": {
    "fromDate": "2026-06-01T00:00:00Z",
    "toDate": "2026-06-03T02:00:00Z",
    "groupBy": "day",
    "stationId": null,
    "chargerId": null
  },
  "items": [
    {
      "voucherTemplateId": "c4d73c88-e215-4ba8-9fe3-c8a7bb7d73be",
      "voucherName": "Khuyến Mãi Mùa Hè",
      "voucherCode": "SUMMER50",
      "issuedCount": 200,
      "usedCount": 50,
      "availableCount": 130,
      "expiredCount": 20,
      "usageRate": 25.0,
      "totalDiscountCost": 1500000.0
    }
  ]
}
```


