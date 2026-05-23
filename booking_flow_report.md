# Báo Cáo Phân Tích & Luồng Hoạt Động Chức Năng Đặt Chỗ Trụ Sạc (Booking)

Tài liệu này được biên soạn để phục vụ làm báo cáo đồ án / báo cáo kỹ thuật. Tài liệu mô tả chi tiết kiến trúc, cơ chế kiểm soát vị trí và các biểu đồ luồng hoạt động (**Sequence Diagram**) phân chia theo từng nghiệp vụ của chức năng **Đặt chỗ trước (Booking)** trong hệ thống sạc xe điện thông minh.

---

## 📌 Các Tham Số & Quy Tắc Cốt Lõi

Dựa trên mã nguồn nghiệp vụ tại [BookingService](file:///d:/LENOVO/Documents/DoAnTotNghiep/src/BackendApi/backend/src/Backend.Application/Services/BookingService.cs):
*   **Tiền cọc mặc định (`BookingDepositAmount`)**: `30,000 VND` (Có áp dụng chiết khấu hạng thành viên qua `LoyaltyService.ApplyBookingMembershipDiscountAsync`).
*   **Thời gian giữ chỗ tối đa**: Tính theo công thức tỷ lệ khoảng cách:
    ```text
    timeoutMinutes = distanceKm * 10 (phút trên mỗi km)
    ```
    Thời gian này được kẹp giới hạn trong khoảng từ **5 phút** (`MinTimeoutMinutes`) đến **60 phút** (`MaxTimeoutMinutes`).
*   **Giới hạn khoảng cách check-in**: Người dùng bắt buộc phải ở trong bán kính **200 mét** quanh trụ sạc để thực hiện quét QR mở khóa phiên sạc đã đặt trước.
*   **Chính sách hoàn tiền**:
    *   *Người dùng tự hủy* hoặc *Quá hạn không đến sạc (Hết hạn)*: Không hoàn lại tiền cọc giữ chỗ.
    *   *Trụ sạc gặp sự cố (Fault/Offline)*: Hệ thống tự động hủy booking và **hoàn trả 100% tiền cọc** vào ví điện tử của user.

---

## 1. Module 1: Đặt Chỗ Trụ Sạc (Create Booking)

Người dùng chọn một trụ sạc sẵn sàng (`AVAILABLE`) từ xa và đặt cọc một khoản tiền để giữ chỗ trụ sạc đó trong một khoảng thời gian dự tính đi đường.

### 🔄 Biểu đồ luồng hoạt động (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant BookingSvc as Booking Service
    participant LoyaltySvc as Loyalty Service
    participant WalletRepo as Wallet Repository
    participant Db as Database (Postgres)

    User->>App: Chọn Trụ sạc, nhập toạ độ & bấm "Đặt chỗ"
    App->>BookingSvc: POST /api/v1/bookings (chargerId, userLat, userLng)
    BookingSvc->>BookingSvc: Kiểm tra quyền sạc (EnsureCanStartAsync)
    BookingSvc->>Db: Lấy thông tin Charger & Kiểm tra status có phải AVAILABLE?
    Db-->>BookingSvc: Charger data (AVAILABLE)
    
    BookingSvc->>Db: Kiểm tra xem Trụ sạc đã có booking nào active chưa và User có đang có booking active nào khác không
    Db-->>BookingSvc: Trả về hợp lệ (Không có trùng lặp)
    
    BookingSvc->>BookingSvc: 1. Tính khoảng cách địa lý (Haversine)<br/>2. Xác định tiền đặt cọc (30k VND)
    
    BookingSvc->>LoyaltySvc: Áp dụng giảm giá đặt cọc theo hạng thành viên (ApplyBookingMembershipDiscountAsync)
    LoyaltySvc-->>BookingSvc: Trả về số tiền cọc thực tế (bookingFee)
    
    BookingSvc->>WalletRepo: Lấy thông tin Ví của User
    WalletRepo-->>BookingSvc: Wallet data (Balance)
    
    alt Số dư ví < bookingFee
        BookingSvc-->>App: Trả về lỗi 400 (Số dư ví không đủ)
    else Số dư ví đủ
        BookingSvc->>BookingSvc: 1. Trừ số dư ví: balance = balance - bookingFee<br/>2. Tính thời gian hết hạn (timeoutMinutes = distanceKm * 10, kẹp trong khoảng [5, 60] phút)
        BookingSvc->>Db: 1. Lưu Giao dịch Ví (BOOKING_FEE)<br/>2. Tạo bản ghi Booking (Status: Pending, BookingCode)<br/>3. Cập nhật trạng thái Charger = RESERVED
        Db-->>BookingSvc: Lưu thành công
        BookingSvc-->>App: Trả về DTO kết quả đặt chỗ thành công (Booking Code, ExpiryTime)
        App->>User: Hiển thị màn hình đếm ngược thời gian giữ chỗ
    end
```

---

## 2. Module 2: Quét Mã QR Nhận Trụ & Check-in (Scan QR Code)

Khi di chuyển đến trạm, người dùng quét mã QR để đối khớp. Nếu toạ độ GPS hợp lệ (dưới 200m) và mã QR chính xác, hệ thống chuyển trạng thái đặt chỗ sang hoạt động (`Active`).

### 🔄 Biểu đồ luồng hoạt động (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant BookingSvc as Booking Service
    participant QrSvc as ChargerQrTokenService
    participant Db as Database (Postgres)

    User->>App: Quét mã QR dán trên Trụ sạc
    App->>BookingSvc: POST /api/v1/bookings/scan-qr (qrCodeData, userLat, userLng)
    BookingSvc->>BookingSvc: Kiểm tra quyền sạc (EnsureCanStart)
    BookingSvc->>QrSvc: Giải mã & Kiểm tra token QR (Validate)
    QrSvc-->>BookingSvc: Trả về ChargerCode (Nếu hợp lệ)
    
    BookingSvc->>Db: Lấy Charger và định vị GPS trạm sạc
    Db-->>BookingSvc: Trả về Charger & GPS data
    
    BookingSvc->>BookingSvc: Tính khoảng cách thực tế giữa User và Trạm (phải <= 200m)
    
    alt Khoảng cách > 200m
        BookingSvc-->>App: Trả về lỗi 400 "Bạn ở quá xa trụ sạc (khoảng cách > 200m)"
    else Khoảng cách <= 200m
        BookingSvc->>Db: Lấy thông tin Booking đang Pending của trụ sạc này
        Db-->>BookingSvc: Trả về Booking (nếu có)
        
        alt Có Booking Pending
            alt Booking thuộc về User khác
                BookingSvc-->>App: Trả về lỗi 400 "Trụ sạc đã được đặt trước bởi người dùng khác"
            else Booking thuộc về chính User này
                BookingSvc->>Db: 1. Cập nhật Booking.Status = Active (Check-in thành công)<br/>2. Giữ nguyên Charger.Status = RESERVED (sẽ tự động đổi sang OCCUPIED khi sạc thực sự khởi chạy)
                Db-->>BookingSvc: Lưu thành công
                BookingSvc-->>App: Trả về SUCCESS (IsReserved = true, BookingId)
            end
        else Không có Booking Pending (Trụ sạc tự do)
            alt Charger.Status != AVAILABLE
                BookingSvc-->>App: Trả về lỗi 400 "Trụ sạc đang bận / không sẵn sàng"
            else Charger.Status == AVAILABLE
                BookingSvc-->>App: Trả về SUCCESS (IsReserved = false)
            end
        end
    end
    
    App->>User: Cho phép bấm "Bắt đầu sạc (Start)" và chuyển đến màn hình phiên sạc
```

---

## 3. Module 3: Hủy & Hết Hạn Đặt Chỗ (Cancel & Refund Policy)

Gồm 3 kịch bản kết thúc vòng đời của một Đặt chỗ: người dùng tự hủy, hệ thống cron tự động hủy do hết hạn, hoặc trạm gặp sự cố khách quan (được hoàn tiền).

### 🔄 Biểu đồ luồng hoạt động (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor UserOrSystem as Tác nhân ngoài
    participant BookingSvc as Booking Service
    participant Db as Database (Postgres)
    participant WalletRepo as Wallet Repository

    alt Kịch bản 1 - Người dùng chủ động Hủy Booking
        UserOrSystem->>BookingSvc: CancelBookingAsync(userId, bookingId)
        BookingSvc->>Db: Kiểm tra Booking.UserId == userId và Status == Pending
        Db-->>BookingSvc: Xác nhận hợp lệ
        BookingSvc->>Db: 1. Cập nhật Booking.Status = Cancelled<br/>2. Giải phóng trụ: Charger.Status = AVAILABLE
        Db-->>BookingSvc: Lưu thành công (Không hoàn trả tiền cọc giữ chỗ)
    
    else Kịch bản 2 - Hết hạn giữ chỗ tự động
        UserOrSystem->>BookingSvc: HandleExpiredBookingAsync(booking)
        BookingSvc->>Db: 1. Cập nhật Booking.Status = Cancelled<br/>2. Giải phóng trụ: Charger.Status = AVAILABLE
        Db-->>BookingSvc: Lưu thành công (Không hoàn trả tiền cọc giữ chỗ)
        
    else Kịch bản 3 - Trụ sạc gặp sự cố kỹ thuật đột xuất
        UserOrSystem->>BookingSvc: HandleChargerFaultAsync(chargerId)
        BookingSvc->>Db: Lấy booking Pending liên quan đến Trụ sạc bị hỏng
        Db-->>BookingSvc: Trả về thông tin Booking của User
        BookingSvc->>Db: Cập nhật Booking.Status = Cancelled
        BookingSvc->>WalletRepo: Lấy ví của User đặt chỗ
        WalletRepo-->>BookingSvc: Trả về thông tin Ví
        BookingSvc->>Db: 1. Hoàn lại 100% tiền cọc vào ví: balance = balance + bookingFee<br/>2. Ghi giao dịch hoàn tiền (TxType: REFUND)
        Db-->>BookingSvc: Lưu thành công
    end
```
