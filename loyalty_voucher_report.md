# Báo Cáo Phân Tích & Luồng Hoạt Động Hệ Thống Loyalty, Point & Voucher

Tài liệu này được biên soạn để phục vụ làm báo cáo đồ án / báo cáo kỹ thuật. Tài liệu mô tả chi tiết kiến trúc, mô hình dữ liệu và các biểu đồ luồng hoạt động (**Sequence Diagram**) phân chia theo từng module nghiệp vụ cụ thể cho hệ thống **Loyalty (Thành viên thân thiết)**, **Tích luỹ điểm (Point)**, và **Mã giảm giá (Voucher)**.

---

## 📌 Các Định Nghĩa Nghiệp Vụ Cốt Lõi

*   **Membership Tier**: Phân cấp hạng thành viên (Bronze, Silver, Gold, Platinum) dựa trên tổng điểm tích lũy trọn đời (`lifetimePoints`). Mỗi hạng thành viên có một hệ số nhân điểm (`pointMultiplier`) và mức chiết khấu dịch vụ riêng.
*   **Point System**: Cơ chế tích lũy điểm khi người dùng thanh toán hóa đơn thành công và tiêu dùng điểm để đổi các phần quà/voucher.
*   **Voucher Exchange Option**: Gói cấu hình cho phép người dùng đổi một lượng điểm hiện có (`currentPoints`) lấy mã giảm giá (Voucher) với thời hạn sử dụng xác định.
*   **Voucher Campaign**: Chiến dịch phát hành voucher hàng loạt của Admin gửi tới các nhóm đối tượng mục tiêu nhất định (tất cả người dùng, nhóm được chọn, hoặc theo hạng thành viên).

---

## 1. Module 1: Membership Tier & Tích Lũy Điểm (Point Earn & Tier Up)

Khi người dùng thanh toán hóa đơn sạc điện thành công, hệ thống tự động tính điểm thưởng dựa trên số tiền thực tế thanh toán và hệ số nhân của hạng hiện tại. Nếu điểm tích lũy trọn đời đạt mốc mới, hệ thống tự động nâng hạng thành viên.

### 🧮 Công thức tích lũy điểm:
*   `base_points = floor(final_amount / 1000) * 10`
*   `earned_points = floor(base_points * point_multiplier)`
*(Trong đó, `final_amount` là số tiền thanh toán thực tế của hóa đơn).*

### 🔄 Biểu đồ luồng hoạt động (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Mobile)
    participant App as Mobile App
    participant InvoiceSvc as Invoice Service (Backend)
    participant LoyaltySvc as Loyalty Service (Backend)
    participant Db as Database (Postgres)

    User->>App: Bấm "Thanh toán hóa đơn" (Ví nội bộ hoặc VNPay)
    App->>InvoiceSvc: Yêu cầu thanh toán hóa đơn
    InvoiceSvc->>InvoiceSvc: Xử lý thanh toán thành công (PAID)
    InvoiceSvc->>LoyaltySvc: Gọi tích điểm EarnPointsAsync(userId, finalAmount, invoiceId)
    
    LoyaltySvc->>Db: Lấy Membership hiện tại của User & Hạng thành viên (Tier)
    Db-->>LoyaltySvc: Membership & Tier data
    
    LoyaltySvc->>LoyaltySvc: 1. Tính base_points = floor(finalAmount / 1000) * 10<br/>2. Tính earned_points = floor(base_points * Tier.pointMultiplier)
    
    LoyaltySvc->>Db: 1. Cộng currentPoints & lifetimePoints cho User<br/>2. Ghi nhật ký bảng `point_transactions` (Type: EARN)
    Db-->>LoyaltySvc: Lưu thành công
    
    LoyaltySvc->>Db: Kiểm tra các mốc Hạng thành viên (Tiers) có minLifetimePoints > lifetimePoints hiện tại
    Db-->>LoyaltySvc: Danh sách Tiers phù hợp nâng hạng
    
    alt Đạt điều kiện nâng hạng mới
        LoyaltySvc->>Db: 1. Cập nhật tierId mới trong user_memberships<br/>2. Ghi nhận thời gian tierAchievedAt = UtcNow
        Db-->>LoyaltySvc: Lưu nâng hạng thành công
    end
    
    LoyaltySvc-->>InvoiceSvc: Hoàn thành xử lý tích điểm & nâng hạng
    InvoiceSvc-->>App: Trả về trạng thái Thanh toán thành công (kèm số điểm tích lũy)
    App->>User: Hiển thị thông báo thanh toán thành công & Điểm tích lũy mới
```

---

## 2. Module 2: Đổi Điểm Lấy Voucher (Redeem Voucher)

Người dùng có thể sử dụng số điểm hiện có của mình để đổi lấy các Voucher giảm giá theo cấu hình có sẵn từ quản trị viên.

### 🔄 Biểu đồ luồng hoạt động (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Mobile)
    participant App as Mobile App
    participant LoyaltySvc as Loyalty Service (Backend)
    participant Db as Database (Postgres)

    User->>App: Xem danh sách gói đổi điểm & chọn gói cần đổi
    App->>LoyaltySvc: GET /api/v1/loyalty/voucher-exchange-options
    LoyaltySvc->>Db: Truy vấn các gói đổi điểm đang hoạt động (`isActive = true` và thời gian hợp lệ)
    Db-->>LoyaltySvc: Trả về danh sách Exchange Options
    LoyaltySvc-->>App: JSON Response (200 OK)
    App->>User: Hiển thị danh sách Voucher đổi điểm
    
    User->>App: Bấm "Xác nhận đổi điểm"
    App->>LoyaltySvc: POST /api/v1/loyalty/redeem-voucher (exchangeOptionId)
    LoyaltySvc->>Db: Lấy thông tin Gói đổi điểm & Membership của User
    Db-->>LoyaltySvc: Gói đổi & Membership data
    
    LoyaltySvc->>LoyaltySvc: Kiểm tra điều kiện:<br/>1. Gói còn số lượng sạc?<br/>2. Người dùng đạt rank tối thiểu (requiredTierCode)?<br/>3. Người dùng đủ điểm (currentPoints >= pointsRequired)?
    
    alt Không đủ điều kiện
        LoyaltySvc-->>App: Trả về lỗi 400 (Ví dụ: "So điểm hiện có không đủ...")
    else Đủ điều kiện
        LoyaltySvc->>Db: Bắt đầu Transaction:<br/>1. Trừ currentPoints, Cộng redeemedPoints<br/>2. Ghi Point Transaction (Type: REDEEM, points = pointsRequired)<br/>3. Tạo User Voucher (Trạng thái: AVAILABLE, expiredAt = Now + validDays)<br/>4. Ghi nhận lịch sử đổi quà `voucher_redemptions` (Status: SUCCESS)
        Db-->>LoyaltySvc: Transaction Commit
        LoyaltySvc-->>App: JSON Response (200 OK, trả về thông tin UserVoucher)
        App->>User: Thông báo Đổi voucher thành công (Voucher lưu vào ví cá nhân)
    end
```

---

## 3. Module 3: Áp Dụng Voucher & Thanh Toán Hóa Đơn (Apply Voucher & Invoice Payment)

Hệ thống cho phép người dùng chọn áp dụng Voucher trước khi thanh toán để xem trước số tiền được giảm giá (Preview). Sau đó, người dùng thực hiện thanh toán thông qua Ví nội bộ hoặc cổng VNPay.

### 🔄 Biểu đồ luồng hoạt động (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant InvoiceCtrl as Invoice Controller
    participant LoyaltySvc as Loyalty Service
    participant Db as Database (Postgres)
    participant VNPay as Cổng thanh toán VNPay

    User->>App: Xem chi tiết Hóa đơn, nhấn "Chọn Voucher"
    App->>InvoiceCtrl: POST /invoices/{id}/apply-voucher (userVoucherId / voucherCode)
    InvoiceCtrl->>LoyaltySvc: Kiểm tra & tính toán giảm giá
    LoyaltySvc->>Db: Lấy hóa đơn & kiểm tra tính hợp lệ của User Voucher (AVAILABLE, chưa quá hạn, đạt giá trị tối thiểu minInvoiceAmount)
    Db-->>LoyaltySvc: Hợp lệ
    LoyaltySvc->>LoyaltySvc: Tính số tiền được giảm (Giảm cố định hoặc Giảm theo % tối đa maxDiscountAmount)
    LoyaltySvc-->>InvoiceCtrl: Trả về originalAmount, discountAmount, finalAmount
    InvoiceCtrl-->>App: Trả về kết quả xem thử (Preview)
    App->>User: Hiển thị số tiền giảm giá và số tiền phải trả thực tế

    alt Trường hợp 1: Thanh toán bằng Ví điện tử nội bộ
        User->>App: Nhấn "Thanh toán bằng ví"
        App->>InvoiceCtrl: POST /invoices/{id}/pay (userVoucherId)
        InvoiceCtrl->>Db: Kiểm tra số dư ví & Thực hiện trừ tiền ví theo finalAmount
        Db-->>InvoiceCtrl: Trừ ví thành công
        InvoiceCtrl->>Db: Cập nhật trạng thái UserVoucher = USED, invoice_id, usedAt = UtcNow
        InvoiceCtrl->>Db: Cập nhật Invoice = PAID, paidAt = UtcNow
        InvoiceCtrl->>LoyaltySvc: Kích hoạt tích điểm thành viên (EarnPointsAsync)
        InvoiceCtrl-->>App: Trả về trạng thái thành công
        App->>User: Thông báo thanh toán thành công & tích điểm
    
    else Trường hợp 2: Thanh toán bằng VNPay
        User->>App: Nhấn "Thanh toán bằng VNPay"
        App->>InvoiceCtrl: POST /invoices/{id}/pay-vnpay (voucherCode)
        InvoiceCtrl->>Db: Khởi tạo giao dịch thanh toán (lưu tạm voucherCode liên kết)
        InvoiceCtrl->>VNPay: Tạo Payment URL dựa trên số tiền thực tế (finalAmount)
        VNPay-->>InvoiceCtrl: Trả về paymentUrl
        InvoiceCtrl-->>App: Trả về paymentUrl
        App->>User: Mở Webview chuyển hướng đến cổng thanh toán VNPay
        User->>VNPay: Thực hiện xác thực OTP ngân hàng & thanh toán
        VNPay->>InvoiceCtrl: Gửi Callback IPN (Trạng thái giao dịch)
        
        alt Thanh toán VNPay thành công
            InvoiceCtrl->>Db: Cập nhật Invoice = PAID, paidAt = UtcNow
            InvoiceCtrl->>Db: Cập nhật UserVoucher = USED, invoice_id, usedAt = UtcNow
            InvoiceCtrl->>LoyaltySvc: Kích hoạt tích điểm thành viên (EarnPointsAsync)
            InvoiceCtrl-->>VNPay: Trả về IPN Acknowledged (RspCode = 00)
        end
    end
```

---

## 4. Module 4: Quản Lý & Phát Chiến Dịch Voucher (Voucher Campaign - Admin)

Hệ thống cung cấp chức năng cho quản trị viên phát hành Voucher hàng loạt tới nhóm đối tượng chỉ định qua các Chiến dịch (Campaign). Ngoài ra, Admin cũng có quyền **Hủy chiến dịch** để thu hồi các voucher chưa được sử dụng.

### 🔄 Biểu đồ luồng hoạt động (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Admin / Operator (CMS Portal)
    participant CMS as CMS Frontend
    participant AdminCtrl as Admin Controller
    participant LoyaltySvc as Loyalty Service
    participant Db as Database (Postgres)

    Admin->>CMS: Cấu hình phát Voucher hàng loạt (Chọn Template, Đối tượng, VoucherCode chung)
    CMS->>AdminCtrl: POST /api/v1/admin/user-vouchers (voucherTemplateId, audienceType, userIds/tierCodes, voucherCode...)
    AdminCtrl->>LoyaltySvc: Thực thi phát hành voucher (IssueCampaignVouchersAsync)
    
    LoyaltySvc->>Db: Kiểm tra Voucher Template hoạt động (isActive)
    Db-->>LoyaltySvc: Voucher Template hợp lệ
    
    LoyaltySvc->>Db: Truy vấn danh sách UserId mục tiêu (ALL_USERS, SELECTED_USERS, hoặc theo Rank Hạng thành viên)
    Db-->>LoyaltySvc: Danh sách UserIds thoả mãn đối tượng
    
    LoyaltySvc->>Db: Tạo bản ghi chiến dịch `voucher_campaigns` (Status: COMPLETED)
    Db-->>LoyaltySvc: Bản ghi chiến dịch được tạo
    
    loop Duyệt từng User trong danh sách
        LoyaltySvc->>Db: Kiểm tra xem User này đã có mã voucherCode này chưa (tránh trùng lặp trong ví cá nhân)
        alt Chưa nhận
            LoyaltySvc->>Db: Lưu bản ghi `user_vouchers` mới (Status: AVAILABLE, campaignId)
        else Đã nhận trước đó
            LoyaltySvc->>LoyaltySvc: Tăng biến skippedCount
        end
    end
    
    LoyaltySvc->>Db: Cập nhật tổng số đã phát (issuedCount) & skippedCount vào bảng `voucher_campaigns`
    Db-->>LoyaltySvc: Cập nhật thành công
    LoyaltySvc-->>AdminCtrl: Trả về kết quả phát (Chiến dịch, tổng phát, danh sách voucher đã sinh)
    AdminCtrl-->>CMS: JSON Response (200 OK)
    CMS->>Admin: Hiển thị bảng tổng kết chiến dịch (Phát thành công X, bỏ qua Y)

    Note over Admin, Db: Trường hợp muốn Hủy chiến dịch phát hành để thu hồi voucher chưa sử dụng
    Admin->>CMS: Nhấn nút "Hủy chiến dịch (Cancel Campaign)"
    CMS->>AdminCtrl: POST /api/v1/admin/voucher-campaigns/{id}/cancel
    AdminCtrl->>LoyaltySvc: CancelCampaignAsync(campaignId)
    LoyaltySvc->>Db: Cập nhật Trạng thái chiến dịch `voucher_campaigns` = CANCELLED
    LoyaltySvc->>Db: Cập nhật toàn bộ `user_vouchers` thuộc chiến dịch có trạng thái AVAILABLE thành CANCELLED (Voucher đã sử dụng USED vẫn giữ nguyên)
    Db-->>LoyaltySvc: Lưu thành công
    LoyaltySvc-->>AdminCtrl: Hoàn thành hủy & thu hồi
    AdminCtrl-->>CMS: JSON Response (200 OK)
    CMS->>Admin: Thông báo Hủy chiến dịch & thu hồi voucher thành công
```
