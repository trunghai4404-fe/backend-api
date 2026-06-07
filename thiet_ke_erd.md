# TÀI LIỆU THIẾT KẾ CƠ SỞ DỮ LIỆU & ERD (SMART EV CHARGING SYSTEM)

Tài liệu này tổng hợp toàn bộ các bảng dữ liệu, thuộc tính (attributes), kiểu dữ liệu, các ràng buộc (constraints) và mối quan hệ giữa các bảng trong hệ thống Quản lý và Vận hành Trạm Sạc Xe Điện Thông Minh. Dữ liệu được đối chiếu trực tiếp từ mã nguồn thực tế ở backend (Entity Framework Core với PostgreSQL), bổ sung đầy đủ các phần còn thiếu trong file báo cáo gốc (như Phân hệ Giá điện động, Quản lý Xe, Voucher và Thông báo).

---

## 1. SƠ ĐỒ QUAN HỆ THỰC THỂ (ERD DIAGRAM)

Dưới đây là sơ đồ ERD tổng quát của toàn bộ hệ thống gồm **31 bảng**. Bạn có thể sao chép đoạn mã Mermaid này để hiển thị trên các công cụ hỗ trợ hoặc Git:

```mermaid
erDiagram
    %% MODULE 1: USERS & AUTHENTICATION
    vehicle_models ||--o{ users : "selected_by"
    users ||--o{ user_roles : "has"
    users ||--o{ otp_requests : "requests"
    users ||--o{ user_devices : "uses"
    users ||--o{ user_external_logins : "has"

    %% MODULE 2 & 3: CHARGING STATION INFRASTRUCTURE & IOT SESSIONS
    stations ||--o{ chargers : "contains"
    chargers ||--o{ charger_heartbeats : "reports"
    chargers ||--o{ charging_sessions : "serves"
    chargers ||--o{ charging_telemetry : "emits"
    chargers ||--o{ charger_commands : "receives"
    chargers ||--o{ bookings : "reserved_by"

    charging_sessions ||--o{ charging_telemetry : "has"
    charging_sessions ||--o{ charger_commands : "has"
    charging_sessions ||--o| invoices : "generates"

    %% MODULE 4: RESERVATIONS & FINANCE
    users ||--o{ bookings : "creates"
    users ||--|| Wallets : "owns"
    users ||--o{ PaymentTransactions : "makes"
    Wallets ||--o{ WalletTransactions : "has"

    %% MODULE 5: LOYALTY & VOUCHERS
    membership_tiers ||--o{ user_memberships : "defines"
    users ||--o| user_memberships : "has"
    users ||--o{ point_transactions : "earns_or_spends"
    user_memberships ||--o{ point_transactions : "records"

    voucher_templates ||--o{ voucher_campaigns : "powers"
    users ||--o{ voucher_campaigns : "creates"
    voucher_templates ||--o{ user_vouchers : "issues"
    voucher_campaigns ||--o{ user_vouchers : "distributes"
    users ||--o{ user_vouchers : "owns"
    user_vouchers ||--o{ invoices : "applied_to"
    invoices ||--o{ user_vouchers : "used_by"

    voucher_templates ||--o{ voucher_exchange_options : "can_be_redeemed_as"
    membership_tiers ||--o{ voucher_exchange_options : "required_for"
    voucher_exchange_options ||--o{ voucher_redemptions : "redeemed_through"
    users ||--o{ voucher_redemptions : "redeems"
    user_vouchers ||--o| voucher_redemptions : "created_by"

    %% MODULE 6: DYNAMIC PRICING CONFIGURATION
    pricing_rules ||--o{ pricing_time_windows : "has_windows"
    pricing_rules ||--o{ pricing_occupancy_rules : "has_occupancy_rules"
    pricing_rules ||--o{ pricing_holidays : "has_holidays"
    stations ||--o{ pricing_rules : "governed_by"
    chargers ||--o{ pricing_rules : "governed_by"

    users ||--o{ pricing_calculation_logs : "calculates_for"
    stations ||--o{ pricing_calculation_logs : "logged_for"
    chargers ||--o{ pricing_calculation_logs : "logged_for"
    charging_sessions ||--o| pricing_calculation_logs : "logged_for"

    %% MODULE 7: PUSH NOTIFICATIONS
    users ||--o{ notifications : "receives"
    notifications ||--o{ notification_read_statuses : "has_read_statuses"
    users ||--o{ notification_read_statuses : "reads"
```

---

## 2. CHI TIẾT CÁC BẢNG THEO MODULE NGHIỆP VỤ

### 2.1. Module 1: Người Dùng, Thiết Bị & Xác Thực (Users & Auth)

#### 1. Bảng `users` (Thông tin tài khoản)
Lưu thông tin cá nhân và thông tin đăng nhập của người dùng.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh người dùng (Guid) |
| `phone` | `varchar(20)` | Unique | Số điện thoại đã xác thực |
| `pending_phone` | `varchar(20)` | Nullable | Số điện thoại chờ xác thực khi đổi số |
| `email` | `varchar(255)` | Unique | Email đã xác thực |
| `pending_email` | `varchar(255)` | Nullable | Email chờ xác thực khi đổi email |
| `full_name` | `varchar(255)` | Nullable | Họ và tên |
| `avatar_url` | `varchar(500)` | Nullable | URL ảnh đại diện của người dùng (Mới cập nhật) |
| `password_hash` | `text` | Not Null | Mật khẩu đã băm |
| `is_verified` | `boolean` | Not Null | Trạng thái xác thực tài khoản |
| `is_active` | `boolean` | Not Null | Trạng thái hoạt động (`true` là hoạt động) |
| `last_login_at` | `timestamptz` | Nullable | Thời điểm đăng nhập gần nhất |
| `vehicle_model_id` | `uuid` | FK | Tham chiếu đến `vehicle_models.id` (Mẫu xe mặc định) |
| `created_at` | `timestamptz` | Not Null | Thời điểm tạo tài khoản |
| `updated_at` | `timestamptz` | Nullable | Thời điểm cập nhật gần nhất |

#### 2. Bảng `user_roles` (Bản đồ phân quyền)
Bảng trung gian lưu vai trò (Roles) của từng tài khoản.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `user_id` | `uuid` | PK, FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `role` | `integer` | PK | Vai trò: `0` (ADMIN), `1` (OPERATOR), `2` (USER) |
| `created_at` | `timestamptz` | Not Null | Thời điểm gán vai trò |

#### 3. Bảng `otp_requests` (Yêu cầu OTP)
Lưu mã OTP phục vụ quy trình xác thực số điện thoại, email hoặc khôi phục mật khẩu.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh yêu cầu OTP |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `purpose` | `varchar(50)` | Not Null | Mục đích: `REGISTER`, `RESET_PASSWORD`, v.v. |
| `code_hash` | `text` | Not Null | Mã OTP đã băm |
| `expired_at` | `timestamptz` | Not Null | Thời điểm hết hạn OTP (mặc định 5 phút) |
| `attempt_count` | `integer` | Not Null | Số lần nhập sai OTP (khóa nếu `>= 5`) |
| `verified_at` | `timestamptz` | Nullable | Thời điểm xác thực thành công |
| `created_at` | `timestamptz` | Not Null | Thời điểm tạo yêu cầu OTP |

#### 4. Bảng `user_devices` (Thiết bị & Token FCM)
Lưu trữ FCM Token của thiết bị người dùng phục vụ push notifications.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh thiết bị |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `fcm_token` | `varchar(500)` | Not Null | Token Firebase Cloud Messaging dùng để push |
| `device_name` | `varchar(255)` | Nullable | Tên thiết bị (Ví dụ: iPhone 15 Pro) |
| `device_os` | `varchar(50)` | Nullable | Hệ điều hành thiết bị (iOS/Android) |
| `last_used_at` | `timestamptz` | Not Null | Lần cuối thiết bị tương tác |

#### 5. Bảng `user_external_logins` (Liên kết đăng nhập bên ngoài)
Bảng này lưu thông tin kết nối giữa tài khoản người dùng và nhà cung cấp xác thực ngoài, hiện đang được sử dụng cho đăng nhập Google.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh bản ghi liên kết |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` |
| `provider` | `varchar(50)` | Not Null | Nhà cung cấp bên ngoài: `GOOGLE` |
| `provider_user_id` | `varchar(255)` | Not Null | ID người dùng bên cung cấp (Google Subject) |
| `email` | `varchar(255)` | Not Null | Email từ nhà cung cấp xác thực |
| `created_at` | `timestamptz` | Not Null | Thời điểm tạo liên kết |
| `updated_at` | `timestamptz` | Nullable | Thời điểm cập nhật liên kết |

> Chú ý: Một user có thể có nhiều external login khác nhau, nhưng mỗi cặp `(provider, provider_user_id)` là duy nhất.

#### 6. Bảng `vehicle_models` (Dòng xe điện)
Lưu trữ thông số kỹ thuật của các dòng xe phục vụ định tuyến hành trình gợi ý sạc.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh mẫu xe |
| `brand` | `varchar(100)` | Not Null | Hãng xe (Ví dụ: VinFast, Tesla) |
| `model_name` | `varchar(100)` | Not Null | Tên dòng xe (Ví dụ: VF8, Model Y) |
| `battery_capacity_kwh` | `double precision`| Not Null | Dung lượng pin tối đa (kWh) |
| `energy_consumption_kwh_per_km` | `double precision`| Not Null | Mức tiêu thụ điện năng trung bình (kWh/km) |
| `image_url` | `varchar(500)` | Nullable | URL hình ảnh mẫu xe |
| `is_active` | `boolean` | Not Null | Trạng thái hiển thị trong app (`true` là hoạt động) |

---

### 2.2. Module 2: Hạ Tầng Trạm Sạc, Trụ Sạc & IoT

#### 6. Bảng `stations` (Trạm sạc)
Thông tin các trạm sạc xe điện vật lý.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh trạm sạc |
| `name` | `varchar(255)` | Not Null | Tên trạm sạc |
| `address` | `text` | Not Null | Địa chỉ chi tiết trạm sạc |
| `lat` | `numeric(10,6)` | Nullable | Vĩ độ GPS |
| `lng` | `numeric(10,6)` | Nullable | Kinh độ GPS |
| `status` | `text` | Not Null | Trạng thái trạm: `ACTIVE`, `INACTIVE` |
| `dynamic_pricing_enabled` | `boolean` | Not Null | Bật/tắt tính năng giá động cho toàn trạm (Mới) |

#### 7. Bảng `chargers` (Trụ sạc)
Chi tiết các trụ sạc thuộc trạm sạc.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh trụ sạc |
| `station_id` | `uuid` | FK | Tham chiếu đến `stations.id` (Không cho xóa nếu còn trụ) |
| `charger_code` | `varchar(100)` | Unique | Mã định danh trụ sạc kết nối MQTT (Not Null) |
| `display_name` | `varchar(255)` | Nullable | Tên hiển thị trụ sạc (Ví dụ: Trụ AC 11kW - 01) |
| `status` | `varchar(50)` | Not Null | Trạng thái: `AVAILABLE`, `OCCUPIED`, `OFFLINE`, `FAULT`, `MAINTENANCE`, `RESERVED` |
| `max_power_w` | `integer` | Not Null | Công suất sạc tối đa (W) |
| `price_per_kwh` | `numeric(12,2)` | Not Null | Giá điện cơ sở trên mỗi kWh (VND) |
| `dynamic_pricing_enabled` | `boolean` | Not Null | Bật/tắt tính năng giá động cho trụ này (Mới) |
| `last_seen_at` | `timestamptz` | Nullable | Lần cuối nhận tín hiệu heartbeat từ ESP32 |

#### 8. Bảng `charger_heartbeats` (Lịch sử Heartbeat)
Log trạng thái kết nối phần cứng gửi lên định kỳ (mỗi 30 giây).
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `bigint` | PK, Identity| Định danh nhịp tim (Tự tăng) |
| `charger_id` | `uuid` | FK | Tham chiếu đến `chargers.id` |
| `ts` | `timestamptz` | Not Null | Thời điểm thiết bị ghi nhận heartbeat |
| `device_status` | `varchar(50)` | Nullable | Trạng thái thiết bị gửi: `ONLINE`, `OFFLINE` |
| `rssi` | `integer` | Nullable | Cường độ sóng WiFi của ESP32 (dBm) |
| `firmware_version` | `varchar(100)` | Nullable | Phiên bản phần mềm nhúng nhúng |
| `ip_address` | `varchar(50)` | Nullable | Địa chỉ IP của thiết bị |
| `payload_json` | `text` | Nullable | Payload JSON gốc phục vụ debug |

---

### 2.3. Module 3: Phiên Sạc, Telemetry & Lệnh Điều Khiển (Sessions & IoT)

#### 9. Bảng `charging_sessions` (Phiên sạc)
Lưu thông tin chi tiết một lần sạc của khách hàng.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh phiên sạc |
| `user_id` | `uuid` | Not Null | Khách hàng thực hiện sạc (Liên kết logic) |
| `charger_id` | `uuid` | FK | Tham chiếu đến `chargers.id` |
| `state` | `varchar(50)` | Not Null | Trạng thái: `CREATED`, `RUNNING`, `PAUSED`, `STOPPED`, `BILLED`, `COMPLETE`, `FAILED`, `CANCALLED` |
| `start_at` | `timestamptz` | Nullable | Thời điểm thực tế bắt đầu sạc |
| `end_at` | `timestamptz` | Nullable | Thời điểm kết thúc sạc |
| `energy_kwh` | `numeric(12,6)` | Not Null | Tổng lượng điện sạc tích lũy (kWh) |
| `cost` | `numeric(12,2)` | Not Null | Số tiền tích lũy tạm tính (VND) |
| `last_energy_wh_total` | `numeric(18,3)`| Nullable | Lượng điện Wh thô cuối cùng của thiết bị dùng tính delta |
| `target_amount` | `numeric(12,2)` | Nullable | Số tiền đích mong muốn sạc (tự động ngắt khi đạt) |
| `currency` | `varchar(10)` | Not Null | Tiền tệ: mặc định `VND` |
| `applied_price_per_kwh` | `numeric(12,2)`| Nullable | Đơn giá điện được chốt tại thời điểm bấm START |
| `pricing_snapshot_json` | `text` | Nullable | Chi tiết cách tính giá điện tại thời điểm bắt đầu sạc |

#### 10. Bảng `charging_telemetry` (Nhật ký Telemetry)
Dữ liệu cảm biến đo đạc chi tiết gửi từ ESP32 lên mỗi 3 giây.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `bigint` | PK, Identity| Định danh bản tin (Tự tăng) |
| `charger_id` | `uuid` | FK | Tham chiếu đến `chargers.id` |
| `session_id` | `uuid` | FK | Tham chiếu đến `charging_sessions.id` |
| `ts` | `timestamptz` | Not Null | Thời điểm đo đạc từ trụ sạc |
| `voltage` | `numeric(12,3)` | Nullable | Hiệu điện thế (V) |
| `current` | `numeric(12,3)` | Nullable | Cường độ dòng điện (A) |
| `power_w` | `numeric(18,3)` | Nullable | Công suất sạc thời điểm (W) |
| `energy_wh_total` | `numeric(18,3)`| Not Null | Tổng điện năng tích lũy cộng dồn thiết bị đo (Wh) |
| `temperature_c` | `numeric(12,3)` | Nullable | Nhiệt độ trụ sạc (°C) |
| `payload_json` | `text` | Nullable | Payload JSON gốc |

#### 11. Bảng `charger_commands` (Lệnh điều khiển)
Lịch sử các lệnh điều khiển gửi xuống thiết bị phần cứng trụ sạc.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh bản ghi lệnh |
| `charger_id` | `uuid` | FK | Tham chiếu đến `chargers.id` |
| `session_id` | `uuid` | FK | Tham chiếu đến `charging_sessions.id` |
| `type` | `varchar(50)` | Not Null | Loại lệnh: `START`, `PAUSE`, `RESUME`, `STOP` |
| `status` | `varchar(50)` | Not Null | Trạng thái: `QUEUED`, `SEND`, `ACKED`, `FAILED`, `TIMEOUT` |
| `requested_at` | `timestamptz` | Not Null | Thời điểm gửi yêu cầu lệnh |
| `acked_at` | `timestamptz` | Nullable | Thời điểm thiết bị phản hồi ACK |
| `failed_at` | `timestamptz` | Nullable | Thời điểm ghi nhận lệnh thất bại |
| `request_payload` | `text` | Nullable | Nội dung lệnh gửi đi |
| `response_payload` | `text` | Nullable | Nội dung thiết bị phản hồi |
| `error_message` | `text` | Nullable | Nội dung lỗi nếu lệnh thất bại |

---

### 2.4. Module 4: Đặt Chỗ, Hóa Đơn & Tài Chính (Reservations & Finance)

#### 12. Bảng `bookings` (Đặt chỗ trước)
Lưu thông tin đặt giữ chỗ trụ sạc từ xa.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh đặt chỗ |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` |
| `charger_id` | `uuid` | FK | Tham chiếu đến `chargers.id` |
| `start_time` | `timestamptz` | Not Null | Thời điểm tạo đặt chỗ |
| `expiry_time` | `timestamptz` | Not Null | Thời điểm hết hạn giữ chỗ check-in |
| `booking_fee` | `numeric(12,2)` | Not Null | Phí cọc giữ chỗ đã trừ từ ví (VND) |
| `distance_km` | `double precision`| Not Null | Khoảng cách người dùng đến trạm lúc đặt (km) |
| `status` | `varchar(50)` | Not Null | Trạng thái: `Pending`, `Active`, `Cancelled`, `Completed` |
| `booking_code` | `varchar(50)` | Unique | Mã đặt chỗ dạng chuỗi hiển thị khách hàng |

#### 13. Bảng `invoices` (Hóa đơn)
Hóa đơn tất toán cho phiên sạc.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh hóa đơn |
| `session_id` | `uuid` | Unique, FK | Tham chiếu đến `charging_sessions.id` |
| `user_id` | `uuid` | Not Null | Liên kết logic khách hàng thanh toán |
| `original_amount` | `numeric(12,2)` | Not Null | Số tiền gốc trước khi giảm giá (VND) |
| `discount_amount` | `numeric(12,2)` | Not Null | Số tiền được giảm do áp dụng voucher (VND) |
| `amount` | `numeric(12,2)` | Not Null | Số tiền thực thu cuối cùng cần thanh toán (VND) |
| `currency` | `varchar(10)` | Not Null | Tiền tệ: mặc định `VND` |
| `status` | `varchar(50)` | Not Null | Trạng thái hóa đơn: `UNPAID`, `PAID`, `CANCELLED`, `REFUNDED` |
| `user_voucher_id` | `uuid` | Nullable, FK| Tham chiếu đến `user_vouchers.id` |
| `paid_at` | `timestamptz` | Nullable | Thời điểm thanh toán thành công |

#### 14. Bảng `Wallets` (Ví điện tử)
Ví điện tử nội bộ lưu số dư tài khoản của khách hàng.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `Id` | `uuid` | PK | Định danh ví |
| `UserId` | `uuid` | Unique, FK | Tham chiếu đến `users.id` |
| `Balance` | `numeric(18,2)` | Not Null | Số dư khả dụng hiện tại (VND) |
| `xmin` | `xid` | Not Null | Token hỗ trợ khóa lạc quan (Optimistic Concurrency) |

#### 15. Bảng `WalletTransactions` (Giao dịch ví)
Lịch sử biến động số dư ví (nạp, thanh toán sạc, trừ cọc, hoàn cọc).
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `Id` | `uuid` | PK | Định danh giao dịch ví |
| `WalletId` | `uuid` | FK | Tham chiếu đến `Wallets.Id` (Xóa cascade) |
| `Amount` | `numeric(18,2)` | Not Null | Số tiền biến động: Dương (+) nạp/hoàn, Âm (-) chi trả |
| `TxType` | `integer` | Not Null | Loại: `1` (TOPUP), `2` (PAYMENT), `3` (REFUND), `4` (BOOKING_FEE), `5` (WITHDRAW) |
| `ReferenceId` | `varchar(100)` | Nullable | Mã hóa đơn hoặc mã giao dịch VNPay liên quan |
| `Description` | `varchar(500)` | Nullable | Nội dung mô tả biến động số dư |

#### 16. Bảng `PaymentTransactions` (Giao dịch cổng VNPay)
Theo dõi các giao dịch nạp ví hoặc thanh toán trực tiếp qua VNPay.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `Id` | `uuid` | PK | Định danh giao dịch cổng thanh toán |
| `UserId` | `uuid` | FK | Tham chiếu đến `users.id` |
| `Amount` | `numeric(18,2)` | Not Null | Số tiền giao dịch thực tế qua cổng (VND) |
| `Currency` | `varchar(10)` | Not Null | Tiền tệ: mặc định `VND` |
| `Provider` | `varchar(50)` | Not Null | Nhà cung cấp: mặc định `VNPAY` |
| `ProviderTransactionId` | `varchar(100)` | Nullable | Mã giao dịch do VNPay trả về |
| `Status` | `integer` | Not Null | Trạng thái: `1` (PENDING), `2` (SUCCESS), `3` (FAILED) |
| `Type` | `integer` | Not Null | Loại: `1` (TOPUP), `2` (INVOICE_PAYMENT) |
| `TargetId` | `uuid` | Nullable | Target đích (Ví dụ: ID hóa đơn hoặc ID ví cần cộng tiền) |
| `Description` | `varchar(500)` | Nullable | Nội dung chuyển khoản |

---

### 2.5. Module 5: Thành Viên Thân Thiết (Loyalty) & Quản Lý Voucher

#### 17. Bảng `membership_tiers` (Hạng thành viên)
Định nghĩa quyền lợi và điều kiện nâng hạng thành viên.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh hạng thành viên |
| `code` | `varchar(50)` | Unique | Mã hạng: `BRONZE`, `SILVER`, `GOLD`, `PLATINUM` |
| `name` | `varchar(100)` | Not Null | Tên hiển thị hạng (Đồng, Bạc, Vàng, Bạch Kim) |
| `level` | `integer` | Unique | Cấp độ hạng (1 -> 4) |
| `min_lifetime_points` | `integer` | Not Null | Điểm tích lũy trọn đời tối thiểu để đạt hạng |
| `point_multiplier` | `numeric(5,2)` | Not Null | Hệ số nhân tích lũy điểm khi sạc (Ví dụ: 1.25) |
| `charging_discount_percent` | `numeric(5,2)`| Not Null | Phần trăm chiết khấu hóa đơn sạc |
| `booking_discount_percent` | `numeric(5,2)` | Not Null | Phần trăm chiết khấu phí cọc giữ chỗ |
| `priority_booking` | `boolean` | Not Null | Quyền ưu tiên đặt chỗ khi trạm bận |
| `benefit_description` | `text` | Nullable | Mô tả quyền lợi của hạng |
| `is_active` | `boolean` | Not Null | Hạng còn kích hoạt sử dụng hay không |

#### 18. Bảng `user_memberships` (Membership người dùng)
Theo dõi hạng và điểm thưởng tích lũy hiện tại của từng khách hàng.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh membership |
| `user_id` | `uuid` | Unique, FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `tier_id` | `uuid` | FK | Tham chiếu đến `membership_tiers.id` |
| `current_points` | `integer` | Not Null | Điểm khả dụng hiện tại dùng để đổi voucher |
| `lifetime_points` | `integer` | Not Null | Tổng điểm tích lũy trọn đời dùng để xét hạng |
| `redeemed_points` | `integer` | Not Null | Tổng số điểm đã quy đổi quà |
| `expired_points` | `integer` | Not Null | Tổng số điểm đã bị hết hạn |
| `last_earned_points_at` | `timestamptz` | Nullable | Thời điểm được cộng điểm gần nhất |
| `tier_achieved_at` | `timestamptz` | Nullable | Thời điểm đạt hạng hiện tại |

#### 19. Bảng `point_transactions` (Lịch sử biến động điểm)
Log chi tiết cộng/trừ điểm thưởng.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh giao dịch điểm |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `membership_id` | `uuid` | FK | Tham chiếu đến `user_memberships.id` |
| `type` | `varchar(50)` | Not Null | Loại biến động: `EARN`, `REDEEM`, `REFUND_DEDUCT`, `EXPIRE`, `ADJUST` |
| `points` | `integer` | Not Null | Điểm biến động (cộng ghi dương, trừ ghi âm) |
| `balance_after` | `integer` | Not Null | Điểm khả dụng còn lại của user sau giao dịch |
| `source_type` | `varchar(50)` | Not Null | Nguồn: `INVOICE`, `VOUCHER_REDEEM`, `REFUND`, `ADMIN` |
| `source_id` | `uuid` | Nullable | ID nguồn tương ứng (Ví dụ: `InvoiceId`, `RedemptionId`) |
| `description` | `varchar(500)` | Nullable | Mô tả chi tiết lý do biến động điểm |
| `expired_at` | `timestamptz` | Nullable | Thời điểm hết hạn của phần điểm được cộng nếu có |
| `created_at` | `timestamptz` | Not Null | Thời điểm thực hiện giao dịch điểm |

#### 20. Bảng `voucher_templates` (Mẫu voucher gốc)
Cấu hình gốc của các loại voucher giảm giá.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh mẫu voucher |
| `code` | `varchar(50)` | Unique | Mã cấu hình nội bộ mẫu |
| `name` | `varchar(255)` | Not Null | Tên hiển thị của voucher |
| `description` | `text` | Nullable | Mô tả điều kiện sử dụng |
| `discount_type` | `varchar(50)` | Not Null | Kiểu giảm giá: `FIXED_AMOUNT`, `PERCENTAGE` |
| `discount_value` | `numeric(12,2)` | Not Null | Giá trị giảm giá (Số tiền hoặc phần trăm) |
| `max_discount_amount` | `numeric(12,2)` | Nullable | Mức giảm tối đa (Áp dụng cho kiểu PERCENTAGE) |
| `min_invoice_amount` | `numeric(12,2)` | Nullable | Giá trị đơn hàng tối thiểu được áp dụng |
| `applicable_type` | `varchar(50)` | Not Null | Phạm vi: `CHARGING_INVOICE`, `BOOKING`, `TOPUP` |
| `usage_limit` | `integer` | Nullable | Giới hạn tối đa số lượng phát hành của mẫu này |
| `used_count` | `integer` | Not Null | Số lượng voucher đã thực tế sử dụng |
| `is_active` | `boolean` | Not Null | Trạng thái hoạt động của mẫu |

#### 21. Bảng `voucher_campaigns` (Chiến dịch phát voucher)
Chiến dịch phát voucher hàng loạt từ Admin.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh chiến dịch |
| `voucher_template_id` | `uuid` | FK | Tham chiếu đến `voucher_templates.id` |
| `name` | `varchar(255)` | Not Null | Tên chiến dịch marketing |
| `audience_type` | `varchar(50)` | Not Null | Target: `ONE_USER`, `SELECTED_USERS`, `ALL_USERS`, `TIER_CODES`, `MIN_TIER_LEVEL` |
| `audience_config_json` | `text` | Nullable | Cấu hình đối tượng nhận dạng JSON |
| `shared_voucher_code` | `varchar(100)` | Not Null | Mã voucher dùng chung cho chiến dịch |
| `use_shared_code` | `boolean` | Not Null | Sử dụng mã chung hay tạo mã riêng biệt cho từng người |
| `issued_from` | `varchar(50)` | Not Null | Nguồn phát: `ADMIN_CAMPAIGN` |
| `expired_at` | `timestamptz` | Nullable | Hạn cuối sử dụng voucher của chiến dịch |
| `total_target_users` | `integer` | Not Null | Tổng số người dùng thuộc diện được phát |
| `issued_count` | `integer` | Not Null | Số voucher đã phát hành thành công |
| `skipped_count` | `integer` | Not Null | Số người bị bỏ qua (Ví dụ: đã sở hữu voucher tương đương) |
| `status` | `varchar(50)` | Not Null | Trạng thái: `COMPLETED`, `CANCELLED` |
| `created_by_user_id` | `uuid` | Nullable, FK| Tham chiếu đến `users.id` (Người tạo chiến dịch) |

#### 22. Bảng `user_vouchers` (Voucher người dùng sở hữu)
Voucher thực tế được liên kết với từng tài khoản để sử dụng thanh toán.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh voucher của user |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `voucher_template_id` | `uuid` | FK | Tham chiếu đến `voucher_templates.id` |
| `campaign_id` | `uuid` | Nullable, FK| Tham chiếu đến `voucher_campaigns.id` |
| `voucher_code` | `varchar(100)` | Not Null | Mã code để áp dụng (Unique theo cặp `user_id` + `voucher_code`) |
| `status` | `varchar(50)` | Not Null | Trạng thái: `AVAILABLE`, `USED`, `EXPIRED`, `CANCELLED` |
| `issued_from` | `varchar(50)` | Not Null | Nguồn: `ADMIN_CAMPAIGN`, `POINT_REDEEM`, `MEMBERSHIP_REWARD`, `SYSTEM_EVENT` |
| `expired_at` | `timestamptz` | Nullable | Thời điểm hết hạn sử dụng voucher |
| `used_at` | `timestamptz` | Nullable | Thời điểm thực tế người dùng đã sử dụng |
| `invoice_id` | `uuid` | Nullable, FK| Tham chiếu đến `invoices.id` (Hóa đơn áp dụng) |
| `created_at` | `timestamptz` | Not Null | Thời điểm phát hành |

#### 23. Bảng `voucher_exchange_options` (Gói đổi điểm)
Định nghĩa danh sách các gói quy đổi điểm lấy mã giảm giá.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh gói đổi quà |
| `voucher_template_id` | `uuid` | FK | Tham chiếu đến `voucher_templates.id` |
| `name` | `varchar(255)` | Not Null | Tên gói đổi quà hiển thị trên app |
| `points_required` | `integer` | Not Null | Số điểm cần để đổi lấy voucher |
| `quantity_limit` | `integer` | Nullable | Giới hạn số lượt đổi tối đa |
| `redeemed_count` | `integer` | Not Null | Số lượng đã quy đổi thực tế |
| `required_tier_id` | `uuid` | Nullable, FK| Tham chiếu hạng tối thiểu để đổi (`membership_tiers.id`) |
| `valid_days` | `integer` | Not Null | Hạn sử dụng của voucher sau khi đổi thành công (ngày) |
| `is_active` | `boolean` | Not Null | Trạng thái hoạt động của gói đổi |
| `start_at` | `timestamptz` | Nullable | Thời điểm bắt đầu cho phép quy đổi |
| `end_at` | `timestamptz` | Nullable | Thời điểm đóng cổng quy đổi |
| `created_at` | `timestamptz` | Not Null | Thời điểm tạo gói đổi |

#### 24. Bảng `voucher_redemptions` (Lịch sử đổi điểm)
Nhật ký chi tiết các lần người dùng thực hiện đổi điểm lấy voucher.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh giao dịch đổi điểm |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `exchange_option_id` | `uuid` | FK | Tham chiếu đến `voucher_exchange_options.id` |
| `user_voucher_id` | `uuid` | Unique, FK | Tham chiếu đến `user_vouchers.id` (Voucher sinh ra) |
| `points_used` | `integer` | Not Null | Số điểm tiêu tốn cho lần giao dịch này |
| `status` | `varchar(50)` | Not Null | Trạng thái quy đổi: `SUCCESS`, `FAILED`, `CANCELLED` |
| `redeemed_at` | `timestamptz` | Not Null | Thời điểm thực hiện quy đổi |

---

### 2.6. Module 6: Cấu Hình Giá Điện Động (Dynamic Pricing)

#### 25. Bảng `pricing_rules` (Luật giá động)
Thiết lập luật cấu hình thay đổi đơn giá điện sạc.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh luật giá |
| `name` | `varchar(255)` | Not Null | Tên luật giá điện |
| `description` | `text` | Nullable | Mô tả chi tiết luật giá |
| `rule_type` | `integer` | Not Null | Loại luật: `0` (TIME_BASED), `1` (OCCUPANCY_BASED), `2` (HOLIDAY), `3` (MANUAL_OVERRIDE) |
| `scope_type` | `integer` | Not Null | Phạm vi: `0` (GLOBAL), `1` (STATION), `2` (CHARGER) |
| `station_id` | `uuid` | Nullable, FK| Luật áp dụng cho Trạm sạc nào (`stations.id`) |
| `charger_id` | `uuid` | Nullable, FK| Luật áp dụng cho riêng Trụ sạc nào (`chargers.id`) |
| `priority` | `integer` | Not Null | Độ ưu tiên của luật (số lớn ưu tiên cao hơn) |
| `multiplier` | `numeric(5,2)` | Nullable | Hệ số nhân giá điện |
| `fixed_price_per_kwh` | `numeric(12,2)` | Nullable | Giá điện cố định áp dụng trực tiếp (Bỏ qua nhân hệ số) |
| `min_price_per_kwh` | `numeric(12,2)` | Nullable | Giá sàn tối thiểu cho phép sau khi tính toán (VND) |
| `max_price_per_kwh` | `numeric(12,2)` | Nullable | Giá trần tối đa cho phép sau khi tính toán (VND) |
| `start_at` | `timestamptz` | Nullable | Thời gian bắt đầu có hiệu lực của luật |
| `end_at` | `timestamptz` | Nullable | Thời gian kết thúc hiệu lực |
| `is_active` | `boolean` | Not Null | Trạng thái hoạt động (`true` là hoạt động) |
| `created_by` | `uuid` | Nullable | ID quản trị viên tạo luật |

#### 26. Bảng `pricing_time_windows` (Khung giờ giá)
Cấu hình hệ số nhân hoặc giá cố định theo khung giờ trong ngày/ngày trong tuần (Peak/Off-peak).

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh khung giờ |
| `pricing_rule_id` | `uuid` | FK | Tham chiếu đến `pricing_rules.id` (Xóa cascade) |
| `day_of_week` | `integer` | Nullable | Ngày trong tuần: `0` (Chủ nhật) -> `6` (Thứ 7). Null: cả tuần |
| `start_time` | `time` | Not Null | Giờ bắt đầu khung giờ (Ví dụ: 18:00) |
| `end_time` | `time` | Not Null | Giờ kết thúc khung giờ (Ví dụ: 22:00) |
| `multiplier` | `numeric(5,2)` | Not Null | Hệ số nhân giá áp dụng (Mặc định: 1.0) |
| `fixed_price_per_kwh` | `numeric(12,2)` | Nullable | Giá cố định áp dụng trực tiếp cho khung giờ này |
| `label` | `varchar(100)` | Nullable | Nhãn mô tả (Ví dụ: Giờ cao điểm tối) |

#### 27. Bảng `pricing_occupancy_rules` (Giá theo occupancy rate)
Cấu hình tăng giá khi trạm sạc đang đông đúc (Tỷ lệ bận của trạm cao).

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh luật occupancy |
| `pricing_rule_id` | `uuid` | FK | Tham chiếu đến `pricing_rules.id` (Xóa cascade) |
| `min_occupancy_rate` | `numeric(5,2)`| Not Null | Tỷ lệ bận tối thiểu của trạm (Ví dụ: 0.70 cho 70%) |
| `max_occupancy_rate` | `numeric(5,2)`| Not Null | Tỷ lệ bận tối đa của trạm |
| `multiplier` | `numeric(5,2)` | Not Null | Hệ số nhân giá áp dụng (Ví dụ: 1.2 cho tăng 20% giá) |
| `label` | `varchar(100)` | Nullable | Nhãn mô tả (Ví dụ: Trạm quá tải) |

#### 28. Bảng `pricing_holidays` (Giá ngày lễ)
Cấu hình thay đổi đơn giá điện trong các dịp nghỉ lễ cụ thể.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh cấu hình ngày lễ |
| `pricing_rule_id` | `uuid` | FK | Tham chiếu đến `pricing_rules.id` (Xóa cascade) |
| `name` | `varchar(255)` | Not Null | Tên ngày lễ (Ví dụ: Tết Nguyên Đán) |
| `holiday_date` | `date` | Not Null | Ngày nghỉ lễ cụ thể |
| `start_time` | `time` | Nullable | Giờ bắt đầu ngày lễ (Mặc định: 00:00) |
| `end_time` | `time` | Nullable | Giờ kết thúc ngày lễ (Mặc định: 23:59) |
| `multiplier` | `numeric(5,2)` | Not Null | Hệ số nhân giá điện trong lễ |
| `fixed_price_per_kwh` | `numeric(12,2)` | Nullable | Giá điện cố định thay thế ngày lễ |

#### 29. Bảng `pricing_calculation_logs` (Nhật ký tính toán giá)
Nhật ký kiểm tra (audit log) ghi nhận chi tiết quy trình tính toán giá tại thời điểm người dùng bắt đầu sạc.

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh log tính toán |
| `user_id` | `uuid` | Not Null | ID người dùng sạc |
| `station_id` | `uuid` | FK | Trạm sạc (`stations.id`) |
| `charger_id` | `uuid` | FK | Trụ sạc (`chargers.id`) |
| `session_id` | `uuid` | Nullable, FK| Phiên sạc phát sinh (`charging_sessions.id`) |
| `base_price_per_kwh` | `numeric(12,2)` | Not Null | Giá gốc chưa tính toán của trụ |
| `time_multiplier` | `numeric(5,2)` | Not Null | Hệ số nhân theo thời gian được áp dụng |
| `occupancy_multiplier` | `numeric(5,2)`| Not Null | Hệ số nhân theo độ bận trạm được áp dụng |
| `holiday_multiplier` | `numeric(5,2)` | Not Null | Hệ số nhân ngày lễ được áp dụng |
| `final_price_per_kwh` | `numeric(12,2)` | Not Null | Giá điện tính toán cuối cùng (đã làm tròn bội số 100đ) |
| `occupancy_rate` | `numeric(5,2)` | Not Null | Tỷ lệ bận của trạm tại thời điểm tính |
| `applied_rules_json` | `text` | Not Null | Mảng JSON chứa ID các rules được áp dụng |
| `calculated_at` | `timestamptz` | Not Null | Thời điểm tính toán giá |

---

### 2.7. Module 7: Hệ Thống Thông Báo Đẩy (Notifications)

#### 30. Bảng `notifications` (Thông báo người dùng)
Quản lý các thông báo cá nhân hoặc toàn bộ hệ thống (Broadcast).
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh thông báo |
| `user_id` | `uuid` | Nullable, FK| Tham chiếu đến `users.id`. Nếu `null`: thông báo toàn hệ thống |
| `title` | `varchar(255)` | Not Null | Tiêu đề thông báo |
| `body` | `text` | Not Null | Nội dung chi tiết thông báo |
| `type` | `varchar(50)` | Not Null | Loại: `SYSTEM`, `PROMOTION`, `SESSION`, `PAYMENT`, `ALERT`, `BOOKING`, `USER`, `NEARBY_AVAILABLE_STATION` |
| `data` | `text` | Nullable | Dữ liệu tùy biến đi kèm dạng JSON |
| `is_sent` | `boolean` | Not Null | Trạng thái đã đẩy qua cổng Firebase FCM hay chưa |
| `scheduled_at` | `timestamptz` | Nullable | Hẹn giờ gửi thông báo đẩy |
| `sent_at` | `timestamptz` | Nullable | Thời gian gửi đẩy thực tế |
| `is_read` | `boolean` | Not Null | Trạng thái đã đọc (Chỉ áp dụng cho thông báo cá nhân) |
| `read_at` | `timestamptz` | Nullable | Thời điểm đọc thông báo cá nhân |

#### 31. Bảng `notification_read_statuses` (Trạng thái đọc tin nhắn chung)
Bảng trung gian để theo dõi trạng thái đọc đối với các thông báo chung toàn hệ thống (Broadcast).
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh trạng thái đọc |
| `notification_id` | `uuid` | FK | Tham chiếu đến `notifications.id` (Xóa cascade) |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `read_at` | `timestamptz` | Not Null | Thời điểm người dùng đọc thông báo chung |

#### 32. Bảng `user_locations` (Vị trí người dùng)
Lưu trữ vị trí GPS gần đây nhất của người dùng.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh bản ghi vị trí |
| `user_id` | `uuid` | Unique, FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `latitude` | `numeric(10,6)` | Not Null | Vĩ độ |
| `longitude` | `numeric(10,6)` | Not Null | Kinh độ |
| `accuracy` | `numeric(10,2)` | Nullable | Độ chính xác GPS (mét) |
| `source` | `varchar(50)` | Not Null | Nguồn cập nhật: `APP_OPEN`, `LOCATION_UPDATE`, `MANUAL_REFRESH` |

#### 33. Bảng `station_suggestion_logs` (Lịch sử gợi ý trạm sạc)
Lưu nhật ký gợi ý trạm sạc để tính cooldown chống spam và thống kê mở thông báo.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh log gợi ý |
| `user_id` | `uuid` | FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `station_id` | `uuid` | Nullable, FK | Tham chiếu đến `stations.id` (Xóa set null) |
| `notification_id` | `uuid` | Nullable, FK | Tham chiếu đến `notifications.id` (Xóa set null) |
| `user_latitude` | `numeric(10,6)` | Not Null | Vĩ độ người dùng khi trigger gợi ý |
| `user_longitude` | `numeric(10,6)` | Not Null | Kinh độ người dùng khi trigger gợi ý |
| `distance_km` | `numeric(10,2)` | Not Null | Khoảng cách từ vị trí user đến trạm sạc gợi ý |
| `available_chargers` | `integer` | Not Null | Số lượng trụ khả dụng lúc gợi ý |
| `status` | `varchar(50)` | Not Null | Trạng thái gợi ý: `PENDING`, `SENT`, `OPENED`, `DISMISSED`, `FAILED` |
| `sent_at` | `timestamptz` | Nullable | Thời điểm gửi FCM thành công |
| `opened_at` | `timestamptz` | Nullable | Thời điểm người dùng mở thông báo |

#### 34. Bảng `user_notification_preferences` (Cấu hình nhận thông báo)
Lưu cấu hình bật/tắt nhận các nhóm thông báo khác nhau của người dùng.
*Kế thừa `BaseEntity` (có `created_at`, `updated_at`).*

| Tên trường | Kiểu dữ liệu (DB) | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh cấu hình |
| `user_id` | `uuid` | Unique, FK | Tham chiếu đến `users.id` (Xóa cascade) |
| `nearby_station_suggestion_enabled` | `boolean` | Not Null, Default: true | Bật/tắt gợi ý trạm sạc trống gần |
| `promotion_enabled` | `boolean` | Not Null, Default: true | Bật/tắt thông báo khuyến mại, sự kiện |
| `session_enabled` | `boolean` | Not Null, Default: true | Bật/tắt thông báo về tiến trình phiên sạc |
| `payment_enabled` | `boolean` | Not Null, Default: true | Bật/tắt thông báo về hóa đơn và thanh toán |

---

## 3. DANH SÁCH CÁC KIỂU DỮ LIỆU ENUM (ENUMS)

Dưới đây là chi tiết giá trị số và chuỗi của các Enum sử dụng trong DB giúp định nghĩa chặt chẽ trạng thái:

### 3.1. Phân quyền & Trạng thái trạm, trụ sạc
*   **`UserRole`** (Lưu dạng số):
    *   `0`: `ADMIN` - Quản trị viên hệ thống.
    *   `1`: `OPERATOR` - Nhân viên vận hành trạm sạc.
    *   `2`: `USER` - Khách hàng sử dụng xe điện.
*   **`StationStatus`** (Lưu dạng chuỗi):
    *   `ACTIVE`: Trạm sạc đang hoạt động bình thường.
    *   `INACTIVE`: Trạm tạm dừng hoạt động hoặc ẩn khỏi bản đồ.
*   **`ChargerStatus`** (Lưu dạng chuỗi):
    *   `AVAILABLE` (0): Sẵn sàng kết nối.
    *   `OCCUPIED` (1): Đang có xe sạc điện.
    *   `OFFLINE` (2): Mất kết nối internet.
    *   `FAULT` (3): Trụ sạc báo lỗi phần cứng.
    *   `MAINTENANCE` (4): Trụ sạc đang được kỹ thuật bảo trì.
    *   `RESERVED` (5): Đã được khách đặt giữ chỗ từ trước.

### 3.2. Phiên sạc & Điều khiển IoT
*   **`SessionState`** (Lưu dạng chuỗi):
    *   `CREATED` (0): Phiên sạc mới được khởi tạo trên ứng dụng di động.
    *   `RUNNING` (1): Trụ sạc đang đóng điện cấp nguồn sạc.
    *   `PAUSED` (2): Phiên sạc tạm dừng.
    *   `STOPPED` (3): Đã ngừng sạc, chốt số điện năng Wh.
    *   `BILLED` (4): Đã lập hóa đơn xong, đang chờ trừ tiền ví hoặc thanh toán.
    *   `COMPLETE` (5): Phiên sạc hoàn tất và hóa đơn đã được thanh toán.
    *   `FAILED` (6): Phiên sạc gặp sự cố lỗi.
    *   `CANCALLED` (7): Đã bị hủy bỏ (Lưu ý: code backend viết sai chính tả là `CANCALLED`).
*   **`CommandType`** (Lưu dạng chuỗi):
    *   `START` (0): Lệnh bắt đầu mở điện sạc.
    *   `PAUSE` (1): Lệnh tạm ngắt dòng điện.
    *   `RESUME` (2): Lệnh mở lại dòng điện sạc.
    *   `STOP` (3): Lệnh kết thúc phiên sạc, ngắt điện hoàn toàn.
*   **`CommandStatus`** (Lưu dạng chuỗi):
    *   `QUEUED` (0): Đang nằm trong hàng đợi chờ gửi đi.
    *   `SEND` (1): Đã gửi tin nhắn MQTT xuống ESP32.
    *   `ACKED` (2): Thiết bị đã phản hồi nhận lệnh thành công.
    *   `FAILED` (3): Lệnh gửi đi bị thất bại.
    *   `TIMEOUT` (4): Lệnh quá thời gian chờ phản hồi (30 giây).

### 3.3. Tài chính & Đặt chỗ
*   **`InvoiceStatus`** (Lưu dạng chuỗi):
    *   `UNPAID` (0): Hóa đơn đang chờ thanh toán.
    *   `PAID` (1): Hóa đơn đã thanh toán xong.
    *   `CANCELLED` (2): Hóa đơn bị hủy bỏ.
    *   `REFUNDED` (3): Hóa đơn đã hoàn lại tiền ví cho khách hàng.
*   **`PaymentStatus`** (Lưu dạng số):
    *   `1`: `PENDING` - Đang chờ xử lý từ phía ngân hàng/cổng VNPay.
    *   `2`: `SUCCESS` - Giao dịch thành công.
    *   `3`: `FAILED` - Giao dịch thất bại.
*   **`PaymentType`** (Lưu dạng số):
    *   `1`: `TOPUP` - Nạp tiền vào ví điện tử.
    *   `2`: `INVOICE_PAYMENT` - Thanh toán trực tiếp hóa đơn sạc qua VNPay.
*   **`WalletTxType`** (Lưu dạng số):
    *   `1`: `TOPUP` - Khách nạp tiền vào ví.
    *   `2`: `PAYMENT` - Khách thanh toán hóa đơn sạc từ ví.
    *   `3`: `REFUND` - Hệ thống hoàn trả tiền vào ví.
    *   `4`: `BOOKING_FEE` - Khấu trừ tiền phí đặt cọc giữ chỗ.
    *   `5`: `WITHDRAW` - Rút tiền khỏi ví.
*   **`BookingStatus`** (Lưu dạng chuỗi):
    *   `Pending` (0): Đang giữ chỗ, chờ người dùng đến check-in.
    *   `Active` (1): Người dùng quét QR check-in thành công, chuyển sang sạc.
    *   `Cancelled` (2): Đã hủy (Chủ động hủy, hết hạn 60p, hoặc trụ gặp sự cố).
    *   `Completed` (3): Hoàn thành chu trình đặt chỗ.

### 3.4. Loyalty & Voucher & Giá điện
*   **`PointTransactionType`** (Lưu dạng chuỗi):
    *   `EARN`: Cộng điểm tích lũy sau khi thanh toán hóa đơn.
    *   `REDEEM`: Trừ điểm khi thực hiện đổi voucher giảm giá.
    *   `REFUND_DEDUCT`: Trừ bớt điểm thưởng đã cộng trước đó do giao dịch bị hoàn trả.
    *   `EXPIRE`: Hủy bỏ lượng điểm đã hết hạn sử dụng.
    *   `ADJUST`: Admin can thiệp điều chỉnh số dư điểm của khách thủ công.
*   **`PointSourceType`** (Lưu dạng chuỗi):
    *   `INVOICE`: Cộng điểm từ hóa đơn sạc.
    *   `VOUCHER_REDEEM`: Tiêu điểm đổi voucher quà tặng.
    *   `REFUND`: Biến động điểm do hoàn tất thủ tục hoàn tiền.
    *   `ADMIN`: Biến động điểm do thao tác từ quản trị viên.
*   **`VoucherDiscountType`** (Lưu dạng chuỗi):
    *   `FIXED_AMOUNT`: Giảm số tiền cụ thể (Ví dụ: Giảm 50.000 VND).
    *   `PERCENTAGE`: Giảm theo tỷ lệ phần trăm (Ví dụ: Giảm 10%).
*   **`VoucherApplicableType`** (Lưu dạng chuỗi):
    *   `CHARGING_INVOICE`: Voucher chỉ dùng thanh toán hóa đơn sạc xe.
    *   `BOOKING`: Voucher chỉ dùng thanh toán phí đặt cọc giữ chỗ.
    *   `TOPUP`: Voucher dùng khi nạp tiền ví điện tử.
*   **`UserVoucherStatus`** (Lưu dạng chuỗi):
    *   `AVAILABLE`: Voucher còn hạn và có khả năng sử dụng.
    *   `USED`: Voucher đã được áp dụng thanh toán thành công.
    *   `EXPIRED`: Voucher đã quá thời hạn sử dụng.
    *   `CANCELLED`: Voucher đã bị thu hồi hoặc hủy bỏ.
*   **`VoucherIssuedFrom`** (Lưu dạng chuỗi):
    *   `ADMIN_CAMPAIGN`: Phát hành từ các chiến dịch marketing.
    *   `POINT_REDEEM`: Người dùng tự dùng điểm tích lũy để đổi lấy.
    *   `MEMBERSHIP_REWARD`: Phần thưởng nâng hạng thành viên.
    *   `SYSTEM_EVENT`: Sự kiện tự động của hệ thống.
*   **`PricingRuleType`** (Lưu dạng số):
    *   `0`: `TIME_BASED` - Tính giá điện động thay đổi theo khung giờ.
    *   `1`: `OCCUPANCY_BASED` - Thay đổi giá theo mức độ bận của trạm.
    *   `2`: `HOLIDAY` - Thay đổi giá điện vào ngày lễ tết.
    *   `3`: `MANUAL_OVERRIDE` - Áp đặt trực tiếp giá cố định đè lên hệ thống.
*   **`PricingScopeType`** (Lưu dạng số):
    *   `0`: `GLOBAL` - Quy mô áp dụng toàn bộ hệ thống.
    *   `1`: `STATION` - Quy mô chỉ áp dụng cho một trạm sạc được chọn.
    *   `2`: `CHARGER` - Quy mô áp dụng riêng biệt cho một trụ sạc duy nhất.

---

## 4. CHI TIẾT CÁC MỐI QUAN HỆ VÀ RÀNG BUỘC KHI XÓA (FOREIGN KEYS)

Để đảm bảo tính toàn vẹn dữ liệu, các quan hệ khóa ngoại (Foreign Keys) được thiết kế chi tiết với hành vi xóa (On Delete) như sau:

| Bảng cha (Parent) | Bảng con (Child) | Khóa ngoại (FK) | Số lượng | Hành vi khi xóa (On Delete) |
| :--- | :--- | :--- | :--- | :--- |
| `vehicle_models` | `users` | `users.vehicle_model_id` | 1 - N | **Set Null** (Giữ nguyên user, gỡ mẫu xe) |
| `users` | `user_roles` | `user_roles.user_id` | 1 - N | **Cascade** (Xóa user sẽ xóa role) |
| `users` | `otp_requests` | `otp_requests.user_id` | 1 - N | **Cascade** (Xóa user sẽ xóa OTP) |
| `users` | `user_devices` | `user_devices.user_id` | 1 - N | **Cascade** (Xóa user sẽ xóa device) |
| `users` | `notifications` | `notifications.user_id` | 1 - N | **Cascade** (Xóa user sẽ xóa thông báo) |
| `users` | `Wallets` | `Wallets.UserId` | 1 - 1 | **Restrict** (Chặn xóa user nếu ví còn tồn tại) |
| `users` | `PaymentTransactions` | `PaymentTransactions.UserId` | 1 - N | **Restrict** (Chặn xóa user nếu có giao dịch cổng) |
| `users` | `bookings` | `bookings.user_id` | 1 - N | **Restrict** (Chặn xóa user nếu có lịch sử đặt) |
| `stations` | `chargers` | `chargers.station_id` | 1 - N | **Restrict** (Chặn xóa trạm nếu đang có trụ sạc) |
| `chargers` | `charger_heartbeats` | `charger_heartbeats.charger_id` | 1 - N | **Restrict** (Chặn xóa trụ nếu có log heartbeat) |
| `chargers` | `charging_sessions` | `charging_sessions.charger_id` | 1 - N | **Restrict** (Chặn xóa trụ nếu có phiên sạc) |
| `chargers` | `charging_telemetry` | `charging_telemetry.charger_id` | 1 - N | **Restrict** (Chặn xóa trụ nếu có dữ liệu đo đạc) |
| `chargers` | `charger_commands` | `charger_commands.charger_id` | 1 - N | **Restrict** (Chặn xóa trụ nếu có lịch sử lệnh) |
| `chargers` | `bookings` | `bookings.charger_id` | 1 - N | **Restrict** (Chặn xóa trụ nếu có người đặt chỗ) |
| `charging_sessions` | `charging_telemetry` | `charging_telemetry.session_id` | 1 - N | **Restrict** (Chặn xóa phiên nếu có dữ liệu đo đạc) |
| `charging_sessions` | `charger_commands` | `charger_commands.session_id` | 1 - N | **Restrict** (Chặn xóa phiên nếu có lịch sử lệnh) |
| `charging_sessions` | `invoices` | `invoices.session_id` | 1 - 0..1 | **Restrict** (Chặn xóa phiên nếu đã xuất hóa đơn) |
| `user_vouchers` | `invoices` | `invoices.user_voucher_id` | 1 - N | **Set Null** (Hóa đơn giữ nguyên, gỡ liên kết voucher)|
| `Wallets` | `WalletTransactions` | `WalletTransactions.WalletId` | 1 - N | **Cascade** (Xóa ví sẽ xóa lịch sử giao dịch ví) |
| `membership_tiers` | `user_memberships` | `user_memberships.tier_id` | 1 - N | **Restrict** (Chặn xóa hạng nếu đang có user thuộc hạng)|
| `users` | `user_memberships` | `user_memberships.user_id` | 1 - 0..1 | **Cascade** (Xóa user sẽ xóa membership) |
| `users` | `point_transactions` | `point_transactions.user_id` | 1 - N | **Cascade** (Xóa user sẽ xóa lịch sử điểm) |
| `user_memberships` | `point_transactions` | `point_transactions.membership_id`| 1 - N | **Cascade** (Xóa membership sẽ xóa lịch sử điểm) |
| `voucher_templates` | `voucher_campaigns` | `voucher_campaigns.voucher_template_id`| 1 - N | **Restrict** (Chặn xóa template nếu đang chạy campaign)|
| `users` | `voucher_campaigns` | `voucher_campaigns.created_by_user_id`| 1 - N | **Set Null** (Campaign giữ nguyên, gỡ admin tạo) |
| `voucher_templates` | `user_vouchers` | `user_vouchers.voucher_template_id`| 1 - N | **Restrict** (Chặn xóa template nếu đã phát cho khách) |
| `voucher_campaigns` | `user_vouchers` | `user_vouchers.campaign_id` | 1 - N | **Set Null** (Gỡ liên kết campaign, giữ voucher khách) |
| `users` | `user_vouchers` | `user_vouchers.user_id` | 1 - N | **Cascade** (Xóa user sẽ xóa voucher của họ) |
| `invoices` | `user_vouchers` | `user_vouchers.invoice_id` | 1 - N | **Set Null** (Gỡ liên kết hóa đơn khỏi voucher) |
| `voucher_templates` | `voucher_exchange_options`| `voucher_exchange_options.voucher_template_id`| 1 - N | **Restrict** (Chặn xóa template nếu đang có gói đổi) |
| `membership_tiers` | `voucher_exchange_options`| `voucher_exchange_options.required_tier_id`| 1 - N | **Restrict** (Chặn xóa hạng nếu đang gán gói đổi) |
| `voucher_exchange_options`| `voucher_redemptions` | `voucher_redemptions.exchange_option_id`| 1 - N | **Restrict** (Chặn xóa gói đổi nếu đã có người redeem)|
| `users` | `voucher_redemptions` | `voucher_redemptions.user_id` | 1 - N | **Cascade** (Xóa user sẽ xóa lịch sử đổi quà) |
| `user_vouchers` | `voucher_redemptions` | `voucher_redemptions.user_voucher_id`| 1 - 0..1 | **Restrict** (Chặn xóa voucher nếu có trong log đổi) |
| `pricing_rules` | `pricing_time_windows`| `pricing_time_windows.pricing_rule_id`| 1 - N | **Cascade** (Xóa luật giá sẽ xóa khung giờ của nó) |
| `pricing_rules` | `pricing_occupancy_rules`| `pricing_occupancy_rules.pricing_rule_id`| 1 - N | **Cascade** (Xóa luật giá sẽ xóa occupancy rule) |
| `pricing_rules` | `pricing_holidays` | `pricing_holidays.pricing_rule_id`| 1 - N | **Cascade** (Xóa luật giá sẽ xóa ngày lễ của nó) |
| `stations` | `pricing_rules` | `pricing_rules.station_id` | 1 - N | **Restrict** (Chặn xóa trạm sạc nếu đang có luật giá) |
| `chargers` | `pricing_rules` | `pricing_rules.charger_id` | 1 - N | **Restrict** (Chặn xóa trụ sạc nếu đang có luật giá) |
| `users` | `pricing_calculation_logs`| `pricing_calculation_logs.user_id`| 1 - N | **Restrict** (Chặn xóa user nếu có log tính giá sạc) |
| `stations` | `pricing_calculation_logs`| `pricing_calculation_logs.station_id`| 1 - N | **Restrict** (Chặn xóa trạm nếu có log tính giá sạc) |
| `chargers` | `pricing_calculation_logs`| `pricing_calculation_logs.charger_id`| 1 - N | **Restrict** (Chặn xóa trụ nếu có log tính giá sạc) |
| `charging_sessions` | `pricing_calculation_logs`| `pricing_calculation_logs.session_id`| 1 - 0..1 | **Set Null** (Gỡ liên kết session khỏi log tính giá) |
| `notifications` | `notification_read_statuses`| `notification_read_statuses.notification_id`| 1 - N | **Cascade** (Xóa thông báo sẽ xóa log đã đọc) |
| `users` | `notification_read_statuses`| `notification_read_statuses.user_id`| 1 - N | **Cascade** (Xóa user sẽ xóa log đã đọc của họ) |
| `users` | `user_locations` | `user_locations.user_id` | 1 - 1 | **Cascade** (Xóa user sẽ xóa vị trí của họ) |
| `users` | `user_notification_preferences` | `user_notification_preferences.user_id` | 1 - 1 | **Cascade** (Xóa user sẽ xóa cấu hình thông báo) |
| `users` | `station_suggestion_logs` | `station_suggestion_logs.user_id` | 1 - N | **Cascade** (Xóa user sẽ xóa lịch sử gợi ý) |
| `stations` | `station_suggestion_logs` | `station_suggestion_logs.station_id` | 1 - N | **Set Null** (Gỡ liên kết trạm khỏi log gợi ý) |
| `notifications` | `station_suggestion_logs` | `station_suggestion_logs.notification_id` | 1 - N | **Set Null** (Gỡ liên kết thông báo khỏi log gợi ý) |

---

## 5. CÁC BẢN MÃ DBML PHÂN TÁCH THEO MODULE (ĐỂ IMPORT NHANH VÀO DBDIAGRAM.IO)

Để thuận tiện cho việc vẽ các sơ đồ ERD nhỏ gọn và chuyên sâu theo từng phân hệ trong báo cáo, dưới đây là bản mã DBML toàn hệ thống và các bản mã DBML phân tách riêng lẻ cho từng module.

---

### 5.1. Bản Mã DBML Toàn Bộ Hệ Thống (32 bảng có Gom Nhóm)

Đoạn mã này chứa đầy đủ 32 bảng và các TableGroup để dbdiagram.io tự động đóng khung phân nhóm trực quan.

```dbml
// Database Markup Language (DBML) cho Smart EV Charging System - Toàn hệ thống

Enum NotificationType {
  SYSTEM
  PROMOTION
  SESSION
  PAYMENT
  ALERT
  BOOKING
  USER
  NEARBY_AVAILABLE_STATION
}

Table users {
  id uuid [pk]
  phone varchar(20) [unique]
  pending_phone varchar(20)
  email varchar(255) [unique]
  pending_email varchar(255)
  full_name varchar(255)
  avatar_url varchar(500)
  password_hash text [not null]
  is_verified boolean [not null]
  is_active boolean [not null, default: true]
  last_login_at timestamptz
  vehicle_model_id uuid
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_roles {
  user_id uuid [pk]
  role integer [pk]
  created_at timestamptz [not null]
}

Table otp_requests {
  id uuid [pk]
  user_id uuid [not null]
  purpose varchar(50) [not null]
  code_hash text [not null]
  expired_at timestamptz [not null]
  attempt_count integer [not null, default: 0]
  verified_at timestamptz
  created_at timestamptz [not null]
}

Table user_devices {
  id uuid [pk]
  user_id uuid [not null]
  fcm_token varchar(500) [not null]
  device_name varchar(255)
  device_os varchar(50)
  last_used_at timestamptz [not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_external_logins {
  id uuid [pk]
  user_id uuid [not null]
  provider varchar(50) [not null]
  provider_user_id varchar(255) [not null]
  email varchar(255) [not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table vehicle_models {
  id uuid [pk]
  brand varchar(100) [not null]
  model_name varchar(100) [not null]
  battery_capacity_kwh double_precision [not null]
  energy_consumption_kwh_per_km double_precision [not null]
  image_url varchar(500)
  is_active boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table stations {
  id uuid [pk]
  name varchar(255) [not null]
  address text [not null]
  lat numeric(10,6)
  lng numeric(10,6)
  status text [not null, default: "ACTIVE"]
  dynamic_pricing_enabled boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table chargers {
  id uuid [pk]
  station_id uuid [not null]
  charger_code varchar(100) [unique, not null]
  display_name varchar(255)
  status varchar(50) [not null, default: "AVAILABLE"]
  max_power_w integer [not null]
  price_per_kwh numeric(12,2) [not null]
  dynamic_pricing_enabled boolean [not null, default: true]
  last_seen_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table charger_heartbeats {
  id bigint [pk, increment]
  charger_id uuid [not null]
  ts timestamptz [not null]
  device_status varchar(50)
  rssi integer
  firmware_version varchar(100)
  ip_address varchar(50)
  payload_json text
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table charging_sessions {
  id uuid [pk]
  user_id uuid [not null]
  charger_id uuid [not null]
  state varchar(50) [not null, default: "CREATED"]
  start_at timestamptz
  end_at timestamptz
  energy_kwh numeric(12,6) [not null, default: 0]
  cost numeric(12,2) [not null, default: 0]
  last_energy_wh_total numeric(18,3)
  target_amount numeric(12,2)
  currency varchar(10) [not null, default: "VND"]
  applied_price_per_kwh numeric(12,2)
  pricing_snapshot_json text
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table charging_telemetry {
  id bigint [pk, increment]
  charger_id uuid [not null]
  session_id uuid [not null]
  ts timestamptz [not null]
  voltage numeric(12,3)
  current numeric(12,3)
  power_w numeric(18,3)
  energy_wh_total numeric(18,3) [not null]
  temperature_c numeric(12,3)
  payload_json text
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table charger_commands {
  id uuid [pk]
  charger_id uuid [not null]
  session_id uuid [not null]
  type varchar(50) [not null]
  status varchar(50) [not null, default: "QUEUED"]
  requested_at timestamptz [not null]
  acked_at timestamptz
  failed_at timestamptz
  request_payload text
  response_payload text
  error_message text
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table bookings {
  id uuid [pk]
  user_id uuid [not null]
  charger_id uuid [not null]
  start_time timestamptz [not null]
  expiry_time timestamptz [not null]
  booking_fee numeric(12,2) [not null]
  distance_km double_precision [not null]
  status varchar(50) [not null, default: "Pending"]
  booking_code varchar(50) [unique, not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table invoices {
  id uuid [pk]
  session_id uuid [unique, not null]
  user_id uuid [not null]
  original_amount numeric(12,2) [not null]
  discount_amount numeric(12,2) [not null, default: 0]
  amount numeric(12,2) [not null]
  currency varchar(10) [not null, default: "VND"]
  status varchar(50) [not null, default: "UNPAID"]
  user_voucher_id uuid
  paid_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table Wallets {
  Id uuid [pk]
  UserId uuid [unique, not null]
  Balance numeric(18,2) [not null, default: 0]
  xmin xid [not null]
  CreatedAt timestamptz [not null]
  UpdatedAt timestamptz
}

Table WalletTransactions {
  Id uuid [pk]
  WalletId uuid [not null]
  Amount numeric(18,2) [not null]
  TxType integer [not null]
  ReferenceId varchar(100)
  Description varchar(500)
  CreatedAt timestamptz [not null]
  UpdatedAt timestamptz
}

Table PaymentTransactions {
  Id uuid [pk]
  UserId uuid [not null]
  Amount numeric(18,2) [not null]
  Currency varchar(10) [not null]
  Provider varchar(50) [not null, default: "VNPAY"]
  ProviderTransactionId varchar(100)
  Status integer [not null]
  Type integer [not null]
  TargetId uuid
  Description varchar(500)
  CreatedAt timestamptz [not null]
  UpdatedAt timestamptz
}

Table membership_tiers {
  id uuid [pk]
  code varchar(50) [unique, not null]
  name varchar(100) [not null]
  level integer [unique, not null]
  min_lifetime_points integer [not null]
  point_multiplier numeric(5,2) [not null, default: 1]
  charging_discount_percent numeric(5,2) [not null, default: 0]
  booking_discount_percent numeric(5,2) [not null, default: 0]
  priority_booking boolean [not null, default: false]
  benefit_description text
  is_active boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_memberships {
  id uuid [pk]
  user_id uuid [unique, not null]
  tier_id uuid [not null]
  current_points integer [not null, default: 0]
  lifetime_points integer [not null, default: 0]
  redeemed_points integer [not null, default: 0]
  expired_points integer [not null, default: 0]
  last_earned_points_at timestamptz
  tier_achieved_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table point_transactions {
  id uuid [pk]
  user_id uuid [not null]
  membership_id uuid [not null]
  type varchar(50) [not null]
  points integer [not null]
  balance_after integer [not null]
  source_type varchar(50) [not null]
  source_id uuid
  description varchar(500)
  expired_at timestamptz
  created_at timestamptz [not null]
}

Table voucher_templates {
  id uuid [pk]
  code varchar(50) [unique, not null]
  name varchar(255) [not null]
  description text
  discount_type varchar(50) [not null]
  discount_value numeric(12,2) [not null]
  max_discount_amount numeric(12,2)
  min_invoice_amount numeric(12,2)
  applicable_type varchar(50) [not null]
  usage_limit integer
  used_count integer [not null, default: 0]
  is_active boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table voucher_campaigns {
  id uuid [pk]
  voucher_template_id uuid [not null]
  name varchar(255) [not null]
  audience_type varchar(50) [not null]
  audience_config_json text
  shared_voucher_code varchar(100) [not null]
  use_shared_code boolean [not null]
  issued_from varchar(50) [not null]
  expired_at timestamptz
  total_target_users integer [not null, default: 0]
  issued_count integer [not null, default: 0]
  skipped_count integer [not null, default: 0]
  status varchar(50) [not null]
  created_by_user_id uuid
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_vouchers {
  id uuid [pk]
  user_id uuid [not null]
  voucher_template_id uuid [not null]
  campaign_id uuid
  voucher_code varchar(100) [not null]
  status varchar(50) [not null, default: "AVAILABLE"]
  issued_from varchar(50) [not null]
  expired_at timestamptz
  used_at timestamptz
  invoice_id uuid
  created_at timestamptz [not null]
}

Table voucher_exchange_options {
  id uuid [pk]
  voucher_template_id uuid [not null]
  name varchar(255) [not null]
  points_required integer [not null]
  quantity_limit integer
  redeemed_count integer [not null, default: 0]
  required_tier_id uuid
  valid_days integer [not null, default: 30]
  is_active boolean [not null, default: true]
  start_at timestamptz
  end_at timestamptz
  created_at timestamptz [not null]
}

Table voucher_redemptions {
  id uuid [pk]
  user_id uuid [not null]
  exchange_option_id uuid [not null]
  user_voucher_id uuid
  points_used integer [not null]
  status varchar(50) [not null]
  redeemed_at timestamptz [not null]
}

Table pricing_rules {
  id uuid [pk]
  name varchar(255) [not null]
  description text
  rule_type integer [not null]
  scope_type integer [not null]
  station_id uuid
  charger_id uuid
  priority integer [not null]
  multiplier numeric(5,2)
  fixed_price_per_kwh numeric(12,2)
  min_price_per_kwh numeric(12,2)
  max_price_per_kwh numeric(12,2)
  start_at timestamptz
  end_at timestamptz
  is_active boolean [not null, default: true]
  created_by uuid
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table pricing_time_windows {
  id uuid [pk]
  pricing_rule_id uuid [not null]
  day_of_week integer
  start_time time [not null]
  end_time time [not null]
  multiplier numeric(5,2) [not null, default: 1]
  fixed_price_per_kwh numeric(12,2)
  label varchar(100)
}

Table pricing_occupancy_rules {
  id uuid [pk]
  pricing_rule_id uuid [not null]
  min_occupancy_rate numeric(5,2) [not null]
  max_occupancy_rate numeric(5,2) [not null]
  multiplier numeric(5,2) [not null, default: 1]
  label varchar(100)
}

Table pricing_holidays {
  id uuid [pk]
  pricing_rule_id uuid [not null]
  name varchar(255) [not null]
  holiday_date date [not null]
  start_time time
  end_time time
  multiplier numeric(5,2) [not null, default: 1]
  fixed_price_per_kwh numeric(12,2)
}

Table pricing_calculation_logs {
  id uuid [pk]
  user_id uuid [not null]
  station_id uuid [not null]
  charger_id uuid [not null]
  session_id uuid
  base_price_per_kwh numeric(12,2) [not null]
  time_multiplier numeric(5,2) [not null, default: 1]
  occupancy_multiplier numeric(5,2) [not null, default: 1]
  holiday_multiplier numeric(5,2) [not null, default: 1]
  final_price_per_kwh numeric(12,2) [not null]
  occupancy_rate numeric(5,2) [not null]
  applied_rules_json text [not null]
  calculated_at timestamptz [not null]
}

Table notifications {
  id uuid [pk]
  user_id uuid
  title varchar(255) [not null]
  body text [not null]
  type NotificationType [not null, default: "SYSTEM"]
  data json
  is_sent boolean [not null, default: false]
  scheduled_at timestamptz
  sent_at timestamptz
  is_read boolean [not null, default: false]
  read_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table notification_read_statuses {
  id uuid [pk]
  notification_id uuid [not null]
  user_id uuid [not null]
  read_at timestamptz [not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_locations {
  id uuid [pk]
  user_id uuid [unique, not null]
  latitude numeric(10,6) [not null]
  longitude numeric(10,6) [not null]
  accuracy numeric(10,2)
  source varchar(50) [not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table station_suggestion_logs {
  id uuid [pk]
  user_id uuid [not null]
  station_id uuid
  notification_id uuid
  user_latitude numeric(10,6) [not null]
  user_longitude numeric(10,6) [not null]
  distance_km numeric(10,2) [not null]
  available_chargers integer [not null]
  status varchar(50) [not null]
  sent_at timestamptz
  opened_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_notification_preferences {
  id uuid [pk]
  user_id uuid [unique, not null]
  nearby_station_suggestion_enabled boolean [not null, default: true]
  promotion_enabled boolean [not null, default: true]
  session_enabled boolean [not null, default: true]
  payment_enabled boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

// Relationships
Ref: users.vehicle_model_id > vehicle_models.id [delete: set null]
Ref: user_roles.user_id > users.id [delete: cascade]
Ref: otp_requests.user_id > users.id [delete: cascade]
Ref: user_devices.user_id > users.id [delete: cascade]
Ref: user_external_logins.user_id > users.id [delete: cascade]

Ref: chargers.station_id > stations.id [delete: restrict]
Ref: charger_heartbeats.charger_id > chargers.id [delete: restrict]
Ref: charging_sessions.charger_id > chargers.id [delete: restrict]
Ref: charging_telemetry.charger_id > chargers.id [delete: restrict]
Ref: charger_commands.charger_id > chargers.id [delete: restrict]
Ref: bookings.charger_id > chargers.id [delete: restrict]

Ref: charging_telemetry.session_id > charging_sessions.id [delete: restrict]
Ref: charger_commands.session_id > charging_sessions.id [delete: restrict]
Ref: invoices.session_id > charging_sessions.id [delete: restrict]

Ref: bookings.user_id > users.id [delete: restrict]
Ref: Wallets.UserId > users.id [delete: restrict]
Ref: PaymentTransactions.UserId > users.id [delete: restrict]
Ref: WalletTransactions.WalletId > Wallets.Id [delete: cascade]

Ref: user_memberships.tier_id > membership_tiers.id [delete: restrict]
Ref: user_memberships.user_id > users.id [delete: cascade]
Ref: point_transactions.user_id > users.id [delete: cascade]
Ref: point_transactions.membership_id > user_memberships.id [delete: cascade]

Ref: voucher_campaigns.voucher_template_id > voucher_templates.id [delete: restrict]
Ref: voucher_campaigns.created_by_user_id > users.id [delete: set null]
Ref: user_vouchers.voucher_template_id > voucher_templates.id [delete: restrict]
Ref: user_vouchers.campaign_id > voucher_campaigns.id [delete: set null]
Ref: user_vouchers.user_id > users.id [delete: cascade]
Ref: invoices.user_voucher_id > user_vouchers.id [delete: set null]
Ref: user_vouchers.invoice_id > invoices.id [delete: set null]

Ref: voucher_exchange_options.voucher_template_id > voucher_templates.id [delete: restrict]
Ref: voucher_exchange_options.required_tier_id > membership_tiers.id [delete: restrict]
Ref: voucher_redemptions.exchange_option_id > voucher_exchange_options.id [delete: restrict]
Ref: voucher_redemptions.user_id > users.id [delete: cascade]
Ref: voucher_redemptions.user_voucher_id > user_vouchers.id [delete: restrict]

Ref: pricing_time_windows.pricing_rule_id > pricing_rules.id [delete: cascade]
Ref: pricing_occupancy_rules.pricing_rule_id > pricing_rules.id [delete: cascade]
Ref: pricing_holidays.pricing_rule_id > pricing_rules.id [delete: cascade]
Ref: pricing_rules.station_id > stations.id [delete: restrict]
Ref: pricing_rules.charger_id > chargers.id [delete: restrict]

Ref: pricing_calculation_logs.user_id > users.id [delete: restrict]
Ref: pricing_calculation_logs.station_id > stations.id [delete: restrict]
Ref: pricing_calculation_logs.charger_id > chargers.id [delete: restrict]
Ref: pricing_calculation_logs.session_id > charging_sessions.id [delete: set null]

Ref: notifications.user_id > users.id [delete: cascade]
Ref: notification_read_statuses.notification_id > notifications.id [delete: cascade]
Ref: notification_read_statuses.user_id > users.id [delete: cascade]
Ref: user_locations.user_id > users.id [delete: cascade]
Ref: user_notification_preferences.user_id > users.id [delete: cascade]
Ref: station_suggestion_logs.user_id > users.id [delete: cascade]
Ref: station_suggestion_logs.station_id > stations.id [delete: set null]
Ref: station_suggestion_logs.notification_id > notifications.id [delete: set null]

TableGroup Users_Authentication {
  users
  user_roles
  otp_requests
  user_devices
  user_external_logins
  vehicle_models
}

TableGroup Infrastructure {
  stations
  chargers
  charger_heartbeats
}

TableGroup Charging_IoT {
  charging_sessions
  charging_telemetry
  charger_commands
}

TableGroup Reservations_Finance {
  bookings
  invoices
  Wallets
  WalletTransactions
  PaymentTransactions
}

TableGroup Loyalty_Vouchers {
  membership_tiers
  user_memberships
  point_transactions
  voucher_templates
  user_vouchers
  voucher_campaigns
  voucher_exchange_options
  voucher_redemptions
}

TableGroup Dynamic_Pricing {
  pricing_rules
  pricing_time_windows
  pricing_occupancy_rules
  pricing_holidays
  pricing_calculation_logs
}

TableGroup Notifications_Module {
  notifications
  notification_read_statuses
  user_locations
  station_suggestion_logs
  user_notification_preferences
}
```

---

### 5.2. DBML Phân Hệ 1: Người Dùng & Xác Thực (Users & Auth)

Bao gồm thông tin tài khoản, vai trò, thiết bị nhận push, liên kết đăng nhập Google và dòng xe.

```dbml
Table users {
  id uuid [pk]
  phone varchar(20) [unique]
  pending_phone varchar(20)
  email varchar(255) [unique]
  pending_email varchar(255)
  full_name varchar(255)
  avatar_url varchar(500)
  password_hash text [not null]
  is_verified boolean [not null]
  is_active boolean [not null, default: true]
  last_login_at timestamptz
  vehicle_model_id uuid
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_roles {
  user_id uuid [pk]
  role integer [pk]
  created_at timestamptz [not null]
}

Table otp_requests {
  id uuid [pk]
  user_id uuid [not null]
  purpose varchar(50) [not null]
  code_hash text [not null]
  expired_at timestamptz [not null]
  attempt_count integer [not null, default: 0]
  verified_at timestamptz
  created_at timestamptz [not null]
}

Table user_devices {
  id uuid [pk]
  user_id uuid [not null]
  fcm_token varchar(500) [not null]
  device_name varchar(255)
  device_os varchar(50)
  last_used_at timestamptz [not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_external_logins {
  id uuid [pk]
  user_id uuid [not null]
  provider varchar(50) [not null]
  provider_user_id varchar(255) [not null]
  email varchar(255) [not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table vehicle_models {
  id uuid [pk]
  brand varchar(100) [not null]
  model_name varchar(100) [not null]
  battery_capacity_kwh double_precision [not null]
  energy_consumption_kwh_per_km double_precision [not null]
  image_url varchar(500)
  is_active boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Ref: users.vehicle_model_id > vehicle_models.id [delete: set null]
Ref: user_roles.user_id > users.id [delete: cascade]
Ref: otp_requests.user_id > users.id [delete: cascade]
Ref: user_devices.user_id > users.id [delete: cascade]
Ref: user_external_logins.user_id > users.id [delete: cascade]
```

---

### 5.3. DBML Phân Hệ 2 & 3: Hạ Tầng Trạm Sạc & Phiên Sạc IoT (Infrastructure & IoT)

Gồm thông tin trạm sạc, trụ sạc, log nhịp tim và dữ liệu cảm biến telemetry sạc thời gian thực.

```dbml
Table stations {
  id uuid [pk]
  name varchar(255) [not null]
  address text [not null]
  lat numeric(10,6)
  lng numeric(10,6)
  status text [not null, default: "ACTIVE"]
  dynamic_pricing_enabled boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table chargers {
  id uuid [pk]
  station_id uuid [not null]
  charger_code varchar(100) [unique, not null]
  display_name varchar(255)
  status varchar(50) [not null, default: "AVAILABLE"]
  max_power_w integer [not null]
  price_per_kwh numeric(12,2) [not null]
  dynamic_pricing_enabled boolean [not null, default: true]
  last_seen_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table charger_heartbeats {
  id bigint [pk, increment]
  charger_id uuid [not null]
  ts timestamptz [not null]
  device_status varchar(50)
  rssi integer
  firmware_version varchar(100)
  ip_address varchar(50)
  payload_json text
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table charging_sessions {
  id uuid [pk]
  user_id uuid [not null] // liên kết ngoài
  charger_id uuid [not null]
  state varchar(50) [not null, default: "CREATED"]
  start_at timestamptz
  end_at timestamptz
  energy_kwh numeric(12,6) [not null, default: 0]
  cost numeric(12,2) [not null, default: 0]
  last_energy_wh_total numeric(18,3)
  target_amount numeric(12,2)
  currency varchar(10) [not null, default: "VND"]
  applied_price_per_kwh numeric(12,2)
  pricing_snapshot_json text
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table charging_telemetry {
  id bigint [pk, increment]
  charger_id uuid [not null]
  session_id uuid [not null]
  ts timestamptz [not null]
  voltage numeric(12,3)
  current numeric(12,3)
  power_w numeric(18,3)
  energy_wh_total numeric(18,3) [not null]
  temperature_c numeric(12,3)
  payload_json text
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table charger_commands {
  id uuid [pk]
  charger_id uuid [not null]
  session_id uuid [not null]
  type varchar(50) [not null]
  status varchar(50) [not null, default: "QUEUED"]
  requested_at timestamptz [not null]
  acked_at timestamptz
  failed_at timestamptz
  request_payload text
  response_payload text
  error_message text
  created_at timestamptz [not null]
  updated_at timestamptz
}

Ref: chargers.station_id > stations.id [delete: restrict]
Ref: charger_heartbeats.charger_id > chargers.id [delete: restrict]
Ref: charging_sessions.charger_id > chargers.id [delete: restrict]
Ref: charging_telemetry.charger_id > chargers.id [delete: restrict]
Ref: charger_commands.charger_id > chargers.id [delete: restrict]
Ref: charging_telemetry.session_id > charging_sessions.id [delete: restrict]
Ref: charger_commands.session_id > charging_sessions.id [delete: restrict]
```

---

### 5.4. DBML Phân Hệ 4: Đặt Chỗ & Tài Chính (Booking, Invoice & Wallet)

Gồm quản lý đặt chỗ trước, hóa đơn, ví điện tử của người dùng và lịch sử nạp ví VNPay.

```dbml
// Khai báo stub (bảng rút gọn để tạo quan hệ logic)
Table users {
  id uuid [pk]
  full_name varchar(255)
}

Table chargers {
  id uuid [pk]
  charger_code varchar(100)
}

Table charging_sessions {
  id uuid [pk]
  state varchar(50)
}

Table user_vouchers {
  id uuid [pk]
  voucher_code varchar(100)
}

// Bảng chi tiết của module
Table bookings {
  id uuid [pk]
  user_id uuid [not null]
  charger_id uuid [not null]
  start_time timestamptz [not null]
  expiry_time timestamptz [not null]
  booking_fee numeric(12,2) [not null]
  distance_km double_precision [not null]
  status varchar(50) [not null, default: "Pending"]
  booking_code varchar(50) [unique, not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table invoices {
  id uuid [pk]
  session_id uuid [unique, not null]
  user_id uuid [not null]
  original_amount numeric(12,2) [not null]
  discount_amount numeric(12,2) [not null, default: 0]
  amount numeric(12,2) [not null]
  currency varchar(10) [not null, default: "VND"]
  status varchar(50) [not null, default: "UNPAID"]
  user_voucher_id uuid
  paid_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table Wallets {
  Id uuid [pk]
  UserId uuid [unique, not null]
  Balance numeric(18,2) [not null, default: 0]
  xmin xid [not null]
  CreatedAt timestamptz [not null]
  UpdatedAt timestamptz
}

Table WalletTransactions {
  Id uuid [pk]
  WalletId uuid [not null]
  Amount numeric(18,2) [not null]
  TxType integer [not null]
  ReferenceId varchar(100)
  Description varchar(500)
  CreatedAt timestamptz [not null]
  UpdatedAt timestamptz
}

Table PaymentTransactions {
  Id uuid [pk]
  UserId uuid [not null]
  Amount numeric(18,2) [not null]
  Currency varchar(10) [not null]
  Provider varchar(50) [not null, default: "VNPAY"]
  ProviderTransactionId varchar(100)
  Status integer [not null]
  Type integer [not null]
  TargetId uuid
  Description varchar(500)
  CreatedAt timestamptz [not null]
  UpdatedAt timestamptz
}

Ref: bookings.user_id > users.id [delete: restrict]
Ref: bookings.charger_id > chargers.id [delete: restrict]
Ref: invoices.session_id > charging_sessions.id [delete: restrict]
Ref: invoices.user_voucher_id > user_vouchers.id [delete: set null]
Ref: Wallets.UserId > users.id [delete: restrict]
Ref: WalletTransactions.WalletId > Wallets.Id [delete: cascade]
Ref: PaymentTransactions.UserId > users.id [delete: restrict]
```

---

### 5.5. DBML Phân Hệ 5: Thành Viên Thân Thiết & Voucher (Loyalty & Vouchers)

Gồm quản lý hạng thành viên, tích lũy điểm thưởng, quy đổi quà và các chương trình voucher.

```dbml
Table users {
  id uuid [pk]
  full_name varchar(255)
}

Table invoices {
  id uuid [pk]
  amount numeric(12,2)
}

Table membership_tiers {
  id uuid [pk]
  code varchar(50) [unique, not null]
  name varchar(100) [not null]
  level integer [unique, not null]
  min_lifetime_points integer [not null]
  point_multiplier numeric(5,2) [not null, default: 1]
  charging_discount_percent numeric(5,2) [not null, default: 0]
  booking_discount_percent numeric(5,2) [not null, default: 0]
  priority_booking boolean [not null, default: false]
  benefit_description text
  is_active boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_memberships {
  id uuid [pk]
  user_id uuid [unique, not null]
  tier_id uuid [not null]
  current_points integer [not null, default: 0]
  lifetime_points integer [not null, default: 0]
  redeemed_points integer [not null, default: 0]
  expired_points integer [not null, default: 0]
  last_earned_points_at timestamptz
  tier_achieved_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table point_transactions {
  id uuid [pk]
  user_id uuid [not null]
  membership_id uuid [not null]
  type varchar(50) [not null]
  points integer [not null]
  balance_after integer [not null]
  source_type varchar(50) [not null]
  source_id uuid
  description varchar(500)
  expired_at timestamptz
  created_at timestamptz [not null]
}

Table voucher_templates {
  id uuid [pk]
  code varchar(50) [unique, not null]
  name varchar(255) [not null]
  description text
  discount_type varchar(50) [not null]
  discount_value numeric(12,2) [not null]
  max_discount_amount numeric(12,2)
  min_invoice_amount numeric(12,2)
  applicable_type varchar(50) [not null]
  usage_limit integer
  used_count integer [not null, default: 0]
  is_active boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table voucher_campaigns {
  id uuid [pk]
  voucher_template_id uuid [not null]
  name varchar(255) [not null]
  audience_type varchar(50) [not null]
  audience_config_json text
  shared_voucher_code varchar(100) [not null]
  use_shared_code boolean [not null]
  issued_from varchar(50) [not null]
  expired_at timestamptz
  total_target_users integer [not null, default: 0]
  issued_count integer [not null, default: 0]
  skipped_count integer [not null, default: 0]
  status varchar(50) [not null]
  created_by_user_id uuid
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_vouchers {
  id uuid [pk]
  user_id uuid [not null]
  voucher_template_id uuid [not null]
  campaign_id uuid
  voucher_code varchar(100) [not null]
  status varchar(50) [not null, default: "AVAILABLE"]
  issued_from varchar(50) [not null]
  expired_at timestamptz
  used_at timestamptz
  invoice_id uuid
  created_at timestamptz [not null]
}

Table voucher_exchange_options {
  id uuid [pk]
  voucher_template_id uuid [not null]
  name varchar(255) [not null]
  points_required integer [not null]
  quantity_limit integer
  redeemed_count integer [not null, default: 0]
  required_tier_id uuid
  valid_days integer [not null, default: 30]
  is_active boolean [not null, default: true]
  start_at timestamptz
  end_at timestamptz
  created_at timestamptz [not null]
}

Table voucher_redemptions {
  id uuid [pk]
  user_id uuid [not null]
  exchange_option_id uuid [not null]
  user_voucher_id uuid
  points_used integer [not null]
  status varchar(50) [not null]
  redeemed_at timestamptz [not null]
}

Ref: user_memberships.tier_id > membership_tiers.id [delete: restrict]
Ref: user_memberships.user_id > users.id [delete: cascade]
Ref: point_transactions.user_id > users.id [delete: cascade]
Ref: point_transactions.membership_id > user_memberships.id [delete: cascade]
Ref: voucher_campaigns.voucher_template_id > voucher_templates.id [delete: restrict]
Ref: voucher_campaigns.created_by_user_id > users.id [delete: set null]
Ref: user_vouchers.voucher_template_id > voucher_templates.id [delete: restrict]
Ref: user_vouchers.campaign_id > voucher_campaigns.id [delete: set null]
Ref: user_vouchers.user_id > users.id [delete: cascade]
Ref: user_vouchers.invoice_id > invoices.id [delete: set null]
Ref: voucher_exchange_options.voucher_template_id > voucher_templates.id [delete: restrict]
Ref: voucher_exchange_options.required_tier_id > membership_tiers.id [delete: restrict]
Ref: voucher_redemptions.exchange_option_id > voucher_exchange_options.id [delete: restrict]
Ref: voucher_redemptions.user_id > users.id [delete: cascade]
Ref: voucher_redemptions.user_voucher_id > user_vouchers.id [delete: restrict]
```

---

### 5.6. DBML Phân Hệ 6: Cấu Hình Giá Điện Động (Dynamic Pricing)

Gồm các luật cấu hình giá theo giờ, theo độ tải trạm, ngày nghỉ lễ và log lưu lịch sử tính giá.

```dbml
Table users {
  id uuid [pk]
}

Table stations {
  id uuid [pk]
  name varchar(255)
}

Table chargers {
  id uuid [pk]
  charger_code varchar(100)
}

Table charging_sessions {
  id uuid [pk]
}

Table pricing_rules {
  id uuid [pk]
  name varchar(255) [not null]
  description text
  rule_type integer [not null]
  scope_type integer [not null]
  station_id uuid
  charger_id uuid
  priority integer [not null]
  multiplier numeric(5,2)
  fixed_price_per_kwh numeric(12,2)
  min_price_per_kwh numeric(12,2)
  max_price_per_kwh numeric(12,2)
  start_at timestamptz
  end_at timestamptz
  is_active boolean [not null, default: true]
  created_by uuid
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table pricing_time_windows {
  id uuid [pk]
  pricing_rule_id uuid [not null]
  day_of_week integer
  start_time time [not null]
  end_time time [not null]
  multiplier numeric(5,2) [not null, default: 1]
  fixed_price_per_kwh numeric(12,2)
  label varchar(100)
}

Table pricing_occupancy_rules {
  id uuid [pk]
  pricing_rule_id uuid [not null]
  min_occupancy_rate numeric(5,2) [not null]
  max_occupancy_rate numeric(5,2) [not null]
  multiplier numeric(5,2) [not null, default: 1]
  label varchar(100)
}

Table pricing_holidays {
  id uuid [pk]
  pricing_rule_id uuid [not null]
  name varchar(255) [not null]
  holiday_date date [not null]
  start_time time
  end_time time
  multiplier numeric(5,2) [not null, default: 1]
  fixed_price_per_kwh numeric(12,2)
}

Table pricing_calculation_logs {
  id uuid [pk]
  user_id uuid [not null]
  station_id uuid [not null]
  charger_id uuid [not null]
  session_id uuid
  base_price_per_kwh numeric(12,2) [not null]
  time_multiplier numeric(5,2) [not null, default: 1]
  occupancy_multiplier numeric(5,2) [not null, default: 1]
  holiday_multiplier numeric(5,2) [not null, default: 1]
  final_price_per_kwh numeric(12,2) [not null]
  occupancy_rate numeric(5,2) [not null]
  applied_rules_json text [not null]
  calculated_at timestamptz [not null]
}

Ref: pricing_time_windows.pricing_rule_id > pricing_rules.id [delete: cascade]
Ref: pricing_occupancy_rules.pricing_rule_id > pricing_rules.id [delete: cascade]
Ref: pricing_holidays.pricing_rule_id > pricing_rules.id [delete: cascade]
Ref: pricing_rules.station_id > stations.id [delete: restrict]
Ref: pricing_rules.charger_id > chargers.id [delete: restrict]
Ref: pricing_calculation_logs.user_id > users.id [delete: restrict]
Ref: pricing_calculation_logs.station_id > stations.id [delete: restrict]
Ref: pricing_calculation_logs.charger_id > chargers.id [delete: restrict]
Ref: pricing_calculation_logs.session_id > charging_sessions.id [delete: set null]
```

---

### 5.7. DBML Phân Hệ 7: Thông Báo Đẩy (Notifications)

Gồm thông tin thông báo hệ thống, trạng thái đọc thông báo, cài đặt ưu tiên của người dùng và log gợi ý trạm gần nhất.

```dbml
Enum NotificationType {
  SYSTEM
  PROMOTION
  SESSION
  PAYMENT
  ALERT
  BOOKING
  USER
  NEARBY_AVAILABLE_STATION
}

Table users {
  id uuid [pk]
  full_name varchar(255)
}

Table stations {
  id uuid [pk]
}

Table notifications {
  id uuid [pk]
  user_id uuid
  title varchar(255) [not null]
  body text [not null]
  type NotificationType [not null, default: "SYSTEM"]
  data json
  is_sent boolean [not null, default: false]
  scheduled_at timestamptz
  sent_at timestamptz
  is_read boolean [not null, default: false]
  read_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table notification_read_statuses {
  id uuid [pk]
  notification_id uuid [not null]
  user_id uuid [not null]
  read_at timestamptz [not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_locations {
  id uuid [pk]
  user_id uuid [unique, not null]
  latitude numeric(10,6) [not null]
  longitude numeric(10,6) [not null]
  accuracy numeric(10,2)
  source varchar(50) [not null]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table station_suggestion_logs {
  id uuid [pk]
  user_id uuid [not null]
  station_id uuid
  notification_id uuid
  user_latitude numeric(10,6) [not null]
  user_longitude numeric(10,6) [not null]
  distance_km numeric(10,2) [not null]
  available_chargers integer [not null]
  status varchar(50) [not null]
  sent_at timestamptz
  opened_at timestamptz
  created_at timestamptz [not null]
  updated_at timestamptz
}

Table user_notification_preferences {
  id uuid [pk]
  user_id uuid [unique, not null]
  nearby_station_suggestion_enabled boolean [not null, default: true]
  promotion_enabled boolean [not null, default: true]
  session_enabled boolean [not null, default: true]
  payment_enabled boolean [not null, default: true]
  created_at timestamptz [not null]
  updated_at timestamptz
}

Ref: notifications.user_id > users.id [delete: cascade]
Ref: notification_read_statuses.notification_id > notifications.id [delete: cascade]
Ref: notification_read_statuses.user_id > users.id [delete: cascade]
Ref: user_locations.user_id > users.id [delete: cascade]
Ref: user_notification_preferences.user_id > users.id [delete: cascade]
Ref: station_suggestion_logs.user_id > users.id [delete: cascade]
Ref: station_suggestion_logs.station_id > stations.id [delete: set null]
Ref: station_suggestion_logs.notification_id > notifications.id [delete: set null]
```


