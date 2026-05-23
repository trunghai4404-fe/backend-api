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
    end

    subgraph Repository [Tầng Repository: AnalyticsRepository]
        NormalizeFilter[1. Chuẩn hóa filter: Khoảng thời gian & Chu kỳ nhóm]
        NormalizeFilter --> FetchRows[2. Truy vấn tối ưu AsNoTracking]
        Sessions --> FetchRows
        Invoices --> FetchRows
        Bookings --> FetchRows
        Payments --> FetchRows
        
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
