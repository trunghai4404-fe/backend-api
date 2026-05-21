# Tài liệu tổng hợp Entity và quan hệ database

Tài liệu này tổng hợp các entity hiện có trong backend để phục vụ vẽ ERD/diagram. Nguồn đối chiếu chính gồm:

- `src/Backend.Domain/Entities`
- `src/Backend.Domain/Enums`
- `src/Backend.Infrastructure/Persistence/Configurations`
- `src/Backend.Infrastructure/Persistence/Migrations/AppDbContextModelSnapshot.cs`

## Quy ước đọc tài liệu

- **Tên bảng** lấy theo cấu hình EF Core hiện tại. Một số bảng dùng `snake_case`, một số bảng vẫn dùng tên mặc định dạng `PascalCase`.
- **Bắt buộc**: `Có` nghĩa là cột không được null; `Không` nghĩa là nullable.
- Các entity kế thừa `BaseEntity` có thêm:
  - `created_at` hoặc `CreatedAt`: thời điểm tạo bản ghi.
  - `updated_at` hoặc `UpdatedAt`: thời điểm cập nhật gần nhất, nullable.
- Các enum được lưu khác nhau tùy cấu hình:
  - Một số enum lưu dạng chuỗi, ví dụ `AVAILABLE`, `UNPAID`, `CREATED`.
  - Một số enum lưu dạng số nguyên, ví dụ `PaymentStatus`, `PaymentType`, `WalletTxType`, `UserRole`.

## Tổng quan các bảng

| STT | Bảng | Entity | Vai trò chính |
|---:|---|---|---|
| 1 | `users` | `User` | Người dùng hệ thống |
| 2 | `user_roles` | `UserRoleMap` | Gán vai trò cho người dùng |
| 3 | `otp_requests` | `OtpRequest` | Lưu OTP phục vụ xác thực |
| 4 | `user_devices` | `UserDevice` | Thiết bị và FCM token của người dùng |
| 5 | `vehicle_models` | `VehicleModel` | Mẫu xe điện và thông số pin |
| 6 | `stations` | `Station` | Trạm sạc |
| 7 | `chargers` | `Charger` | Trụ sạc thuộc trạm |
| 8 | `charger_heartbeats` | `ChargerHeartbeat` | Log heartbeat của trụ sạc |
| 9 | `charging_sessions` | `ChargingSession` | Phiên sạc |
| 10 | `charging_telemetry` | `ChargingTelemetry` | Dữ liệu telemetry trong phiên sạc |
| 11 | `charger_commands` | `ChargerCommand` | Lệnh gửi xuống trụ sạc |
| 12 | `invoices` | `Invoice` | Hóa đơn của phiên sạc |
| 13 | `PaymentTransactions` | `PaymentTransaction` | Giao dịch thanh toán qua cổng thanh toán |
| 14 | `Wallets` | `Wallet` | Ví người dùng |
| 15 | `WalletTransactions` | `WalletTransaction` | Lịch sử biến động ví |
| 16 | `bookings` | `Booking` | Đặt chỗ trụ sạc |
| 17 | `notifications` | `Notification` | Thông báo người dùng |
| 18 | `membership_tiers` | `MembershipTier` | Cấu hình hạng thành viên |
| 19 | `user_memberships` | `UserMembership` | Trạng thái membership và điểm hiện tại của user |
| 20 | `point_transactions` | `PointTransaction` | Lịch sử cộng/trừ điểm |
| 21 | `voucher_templates` | `VoucherTemplate` | Mẫu voucher gốc do admin cấu hình |
| 22 | `voucher_campaigns` | `VoucherCampaign` | Chiến dịch phát voucher cho 1 user, nhóm user, toàn bộ user hoặc theo rank |
| 23 | `user_vouchers` | `UserVoucher` | Voucher thực tế user sở hữu |
| 24 | `voucher_exchange_options` | `VoucherExchangeOption` | Gói đổi điểm lấy voucher |
| 25 | `voucher_redemptions` | `VoucherRedemption` | Lịch sử user đổi điểm lấy voucher |

## Enum và status

### `UserRole`

Dùng tại bảng `user_roles`, cột `role`. Hiện được lưu dạng số nguyên.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `ADMIN` | 0 | Quản trị viên |
| `OPERATOR` | 1 | Nhân sự vận hành |
| `USER` | 2 | Người dùng thông thường |

### `StationStatus`

Dùng tại bảng `stations`, cột `status`. Lưu dạng chuỗi, có check constraint chỉ cho phép `ACTIVE`, `INACTIVE`.

| Giá trị | Ý nghĩa |
|---|---|
| `ACTIVE` | Trạm đang hoạt động |
| `INACTIVE` | Trạm ngừng hoạt động hoặc bị ẩn |

### `ChargerStatus`

Dùng tại bảng `chargers`, cột `status`. Lưu dạng chuỗi.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `AVAILABLE` | 0 | Trụ sẵn sàng nhận phiên sạc hoặc đặt chỗ |
| `OCCUPIED` | 1 | Trụ đang có phiên sạc đang chạy hoặc tạm dừng |
| `OFFLINE` | 2 | Trụ mất kết nối |
| `FAULT` | 3 | Trụ báo lỗi |
| `MAINTENANCE` | 4 | Trụ đang bảo trì |
| `RESERVED` | 5 | Trụ đã được đặt chỗ trước |

### `SessionState`

Dùng tại bảng `charging_sessions`, cột `state`. Lưu dạng chuỗi.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `CREATED` | 0 | Phiên sạc đã được tạo, chưa chạy |
| `RUNNING` | 1 | Đang sạc |
| `PAUSED` | 2 | Tạm dừng sạc |
| `STOPPED` | 3 | Đã dừng sạc, chuẩn bị chốt dữ liệu |
| `BILLED` | 4 | Đã kết thúc và đã tạo hóa đơn, chờ thanh toán |
| `COMPLETE` | 5 | Đã thanh toán xong |
| `FAILED` | 6 | Phiên sạc thất bại |
| `CANCALLED` | 7 | Đã hủy. Lưu ý: tên enum trong code đang viết là `CANCALLED` |

### `CommandType`

Dùng tại bảng `charger_commands`, cột `type`. Lưu dạng chuỗi.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `START` | 0 | Bắt đầu sạc |
| `PAUSE` | 1 | Tạm dừng sạc |
| `RESUME` | 2 | Tiếp tục sạc |
| `STOP` | 3 | Dừng sạc |

### `CommandStatus`

Dùng tại bảng `charger_commands`, cột `status`. Lưu dạng chuỗi.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `QUEUED` | 0 | Lệnh đã được xếp hàng chờ gửi |
| `SEND` | 1 | Lệnh đã gửi xuống thiết bị |
| `ACKED` | 2 | Thiết bị đã xác nhận thành công |
| `FAILED` | 3 | Lệnh thất bại |
| `TIMEOUT` | 4 | Lệnh quá thời gian chờ |

### `InvoiceStatus`

Dùng tại bảng `invoices`, cột `status`. Lưu dạng chuỗi.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `UNPAID` | 0 | Chưa thanh toán |
| `PAID` | 1 | Đã thanh toán |
| `CANCELLED` | 2 | Hóa đơn đã hủy |
| `REFUNDED` | 3 | Hóa đơn đã hoàn tiền |

### `PaymentStatus`

Dùng tại bảng `PaymentTransactions`, cột `Status`. Hiện được lưu dạng số nguyên.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `PENDING` | 1 | Đang chờ kết quả thanh toán |
| `SUCCESS` | 2 | Thanh toán thành công |
| `FAILED` | 3 | Thanh toán thất bại |

### `PaymentType`

Dùng tại bảng `PaymentTransactions`, cột `Type`. Hiện được lưu dạng số nguyên.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `TOPUP` | 1 | Nạp tiền vào ví |
| `INVOICE_PAYMENT` | 2 | Thanh toán hóa đơn |

### `WalletTxType`

Dùng tại bảng `WalletTransactions`, cột `TxType`. Hiện được lưu dạng số nguyên.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `TOPUP` | 1 | Nạp tiền |
| `PAYMENT` | 2 | Thanh toán |
| `REFUND` | 3 | Hoàn tiền |
| `BOOKING_FEE` | 4 | Phí đặt chỗ |
| `WITHDRAW` | 5 | Rút tiền |

### `BookingStatus`

Dùng tại bảng `bookings`, cột `status`. Lưu dạng chuỗi.

| Giá trị | Số | Ý nghĩa |
|---|---:|---|
| `Pending` | 0 | Đang giữ chỗ, chờ người dùng đến hoặc quét QR |
| `Active` | 1 | Booking đã được dùng để bắt đầu phiên sạc |
| `Cancelled` | 2 | Booking đã hủy, hết hạn hoặc không còn hiệu lực |
| `Completed` | 3 | Booking đã hoàn thành |

### `NotificationType`

Dùng tại bảng `notifications`, cột `type`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `SYSTEM` | Thông báo hệ thống |
| `PROMOTION` | Thông báo khuyến mãi |
| `SESSION` | Thông báo liên quan phiên sạc |
| `PAYMENT` | Thông báo liên quan thanh toán |
| `ALERT` | Thông báo cảnh báo |

### `PointTransactionType`

Dùng tại bảng `point_transactions`, cột `type`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `EARN` | Cộng điểm cho user |
| `REDEEM` | Trừ điểm khi đổi voucher |
| `REFUND_DEDUCT` | Trừ điểm do hoàn tiền/refund |
| `EXPIRE` | Trừ điểm do hết hạn |
| `ADJUST` | Admin điều chỉnh điểm thủ công |

### `PointSourceType`

Dùng tại bảng `point_transactions`, cột `source_type`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `INVOICE` | Điểm phát sinh từ hóa đơn |
| `VOUCHER_REDEEM` | Điểm phát sinh từ giao dịch đổi voucher |
| `REFUND` | Điểm phát sinh từ xử lý hoàn tiền |
| `ADMIN` | Điểm phát sinh từ thao tác admin |

### `VoucherDiscountType`

Dùng tại bảng `voucher_templates`, cột `discount_type`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `FIXED_AMOUNT` | Giảm số tiền cố định |
| `PERCENTAGE` | Giảm theo phần trăm |

### `VoucherApplicableType`

Dùng tại bảng `voucher_templates`, cột `applicable_type`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `CHARGING_INVOICE` | Áp dụng cho hóa đơn sạc |
| `BOOKING` | Áp dụng cho phí đặt chỗ |
| `TOPUP` | Áp dụng cho giao dịch nạp ví |

### `UserVoucherStatus`

Dùng tại bảng `user_vouchers`, cột `status`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `AVAILABLE` | Voucher còn khả dụng |
| `USED` | Voucher đã được sử dụng |
| `EXPIRED` | Voucher đã hết hạn |
| `CANCELLED` | Voucher đã bị hủy |

### `VoucherIssuedFrom`

Dùng tại bảng `user_vouchers`, cột `issued_from`, và bảng `voucher_campaigns`, cột `issued_from`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `ADMIN_CAMPAIGN` | Voucher được phát từ chiến dịch admin |
| `POINT_REDEEM` | Voucher được tạo khi user đổi điểm |
| `MEMBERSHIP_REWARD` | Voucher thưởng theo membership |
| `SYSTEM_EVENT` | Voucher từ sự kiện/hệ thống |

### `VoucherCampaignAudienceType`

Dùng tại bảng `voucher_campaigns`, cột `audience_type`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `ONE_USER` | Gửi cho đúng một user |
| `SELECTED_USERS` | Gửi cho danh sách user được chọn |
| `ALL_USERS` | Gửi cho toàn bộ user đang hoạt động |
| `TIER_CODES` | Gửi cho user thuộc một hoặc nhiều hạng membership |
| `MIN_TIER_LEVEL` | Gửi cho user có level membership từ mức tối thiểu trở lên |

### `VoucherCampaignStatus`

Dùng tại bảng `voucher_campaigns`, cột `status`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `COMPLETED` | Chiến dịch đã phát voucher xong |
| `CANCELLED` | Chiến dịch đã bị hủy |

### `VoucherRedemptionStatus`

Dùng tại bảng `voucher_redemptions`, cột `status`. Lưu dạng chuỗi.

| Giá trị | Ý nghĩa |
|---|---|
| `SUCCESS` | Đổi voucher thành công |
| `FAILED` | Đổi voucher thất bại |
| `CANCELLED` | Giao dịch đổi voucher bị hủy |

## Chi tiết từng bảng

## 1. Bảng `users`

Lưu thông tin tài khoản người dùng.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh người dùng |
| `phone` | `varchar(20)` | Không | Unique | Số điện thoại đã xác thực hoặc đang sử dụng |
| `pending_phone` | `varchar(20)` | Không |  | Số điện thoại đang chờ xác thực khi đổi số |
| `email` | `varchar(255)` | Không | Unique | Email đã xác thực hoặc đang sử dụng |
| `pending_email` | `varchar(255)` | Không |  | Email đang chờ xác thực khi đổi email |
| `full_name` | `varchar(255)` | Không |  | Họ tên người dùng |
| `password_hash` | `text` | Có |  | Mật khẩu đã hash |
| `is_verified` | `boolean` | Có |  | Đánh dấu tài khoản đã xác thực |
| `is_active` | `boolean` | Có |  | Đánh dấu tài khoản còn hoạt động |
| `last_login_at` | `timestamp with time zone` | Không |  | Thời điểm đăng nhập gần nhất |
| `vehicle_model_id` | `uuid` | Không | FK -> `vehicle_models.id` | Mẫu xe người dùng đang chọn |
| `created_at` | `timestamp with time zone` | Có |  | Thời điểm tạo |
| `updated_at` | `timestamp with time zone` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Một `users` có nhiều `user_roles`.
- Một `users` có thể chọn một `vehicle_models`; khi xóa mẫu xe thì `vehicle_model_id` được set null.
- Một `users` có một `Wallets`.
- Một `users` có nhiều `otp_requests`, `user_devices`, `notifications`, `bookings`, `PaymentTransactions`.

## 2. Bảng `user_roles`

Bảng trung gian lưu vai trò của người dùng.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `user_id` | `uuid` | Có | PK, FK -> `users.id` | Người dùng được gán role |
| `role` | `integer` | Có | PK | Vai trò theo enum `UserRole` |
| `created_at` | `timestamp with time zone` | Có |  | Thời điểm gán role |

Khóa chính là khóa ghép gồm `user_id` và `role`, đảm bảo một người dùng không bị gán trùng cùng một role.

## 3. Bảng `otp_requests`

Lưu yêu cầu OTP dùng cho đăng ký, xác thực hoặc đổi thông tin.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh OTP request |
| `user_id` | `uuid` | Có | FK -> `users.id` | Người dùng nhận OTP |
| `purpose` | `varchar(50)` | Có | Index cùng `user_id`, `created_at` | Mục đích OTP, ví dụ đăng ký hoặc reset mật khẩu |
| `code_hash` | `text` | Có |  | Mã OTP đã hash |
| `expired_at` | `timestamp with time zone` | Có |  | Thời điểm hết hạn |
| `attempt_count` | `integer` | Có |  | Số lần nhập thử |
| `verified_at` | `timestamp with time zone` | Không |  | Thời điểm xác thực thành công |
| `created_at` | `timestamp with time zone` | Có | Index cùng `user_id`, `purpose` | Thời điểm tạo OTP |

Quan hệ:

- Nhiều `otp_requests` thuộc một `users`.
- Khi xóa user, OTP liên quan bị xóa theo cascade.

## 4. Bảng `user_devices`

Lưu thiết bị đăng nhập và FCM token để gửi push notification.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh thiết bị |
| `user_id` | `uuid` | Có | FK -> `users.id`, Index | Chủ sở hữu thiết bị |
| `fcm_token` | `varchar(500)` | Có | Index | Token Firebase Cloud Messaging |
| `device_name` | `varchar(255)` | Không |  | Tên thiết bị |
| `device_os` | `varchar(50)` | Không |  | Hệ điều hành thiết bị |
| `last_used_at` | `timestamp with time zone` | Có |  | Thời điểm thiết bị được dùng gần nhất |
| `created_at` | `timestamp with time zone` | Có |  | Thời điểm tạo |
| `updated_at` | `timestamp with time zone` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Nhiều `user_devices` thuộc một `users`.
- Khi xóa user, device liên quan bị xóa theo cascade.

## 5. Bảng `vehicle_models`

Lưu thông số kỹ thuật của mẫu xe điện.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh mẫu xe |
| `brand` | `varchar(100)` | Có | Unique cùng `model_name` | Hãng xe |
| `model_name` | `varchar(100)` | Có | Unique cùng `brand` | Tên dòng xe |
| `battery_capacity_kwh` | `double precision` | Có |  | Dung lượng pin, đơn vị kWh |
| `energy_consumption_kwh_per_km` | `double precision` | Có |  | Mức tiêu thụ điện trung bình, đơn vị kWh/km |
| `image_url` | `varchar(500)` | Không |  | URL ảnh đại diện xe |
| `is_active` | `boolean` | Có | Default `true` | Xe có còn hiển thị để chọn hay không |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không | Default `now()` | Thời điểm cập nhật |

Quan hệ:

- Một `vehicle_models` có thể được nhiều `users` chọn.

## 6. Bảng `stations`

Lưu thông tin trạm sạc.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh trạm |
| `name` | `varchar(255)` | Có |  | Tên trạm |
| `address` | `text` | Có |  | Địa chỉ trạm |
| `lat` | `numeric(10,6)` | Không |  | Vĩ độ |
| `lng` | `numeric(10,6)` | Không |  | Kinh độ |
| `status` | `text` | Có | Default `ACTIVE`, check `ACTIVE/INACTIVE` | Trạng thái trạm |
| `created_at` | `timestamp with time zone` | Có |  | Thời điểm tạo |
| `updated_at` | `timestamp with time zone` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Một `stations` có nhiều `chargers`.
- Không cho xóa station nếu còn charger tham chiếu do `DeleteBehavior.Restrict`.

## 7. Bảng `chargers`

Lưu thông tin từng trụ sạc.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh trụ sạc |
| `station_id` | `uuid` | Có | FK -> `stations.id`, Index | Trạm chứa trụ sạc |
| `charger_code` | `varchar(100)` | Có | Unique | Mã định danh trụ, dùng để giao tiếp thiết bị |
| `display_name` | `varchar(255)` | Không |  | Tên hiển thị |
| `status` | `varchar(50)` | Có | Default `AVAILABLE` | Trạng thái trụ sạc |
| `max_power_w` | `integer` | Có |  | Công suất tối đa, đơn vị W |
| `price_per_kwh` | `numeric(12,2)` | Có |  | Đơn giá mỗi kWh |
| `last_seen_at` | `timestamptz` | Không |  | Lần cuối nhận tín hiệu từ trụ |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không | Default `now()` | Thời điểm cập nhật |

Quan hệ:

- Nhiều `chargers` thuộc một `stations`.
- Một `chargers` có nhiều `charging_sessions`, `charging_telemetry`, `charger_commands`, `charger_heartbeats`, `bookings`.

## 8. Bảng `charger_heartbeats`

Lưu log heartbeat định kỳ của trụ sạc.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `bigint` | Có | PK, identity | Định danh heartbeat |
| `charger_id` | `uuid` | Có | FK -> `chargers.id`, Index cùng `ts` | Trụ gửi heartbeat |
| `ts` | `timestamptz` | Có | Index cùng `charger_id` | Thời điểm thiết bị gửi heartbeat |
| `device_status` | `varchar(50)` | Không |  | Trạng thái thiết bị gửi lên, ví dụ `ONLINE`, `OFFLINE` |
| `rssi` | `integer` | Không |  | Cường độ tín hiệu WiFi, đơn vị dBm |
| `firmware_version` | `varchar(100)` | Không |  | Phiên bản firmware |
| `ip_address` | `varchar(50)` | Không |  | IP thiết bị |
| `payload_json` | `text` | Không |  | Payload gốc từ thiết bị |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không | Default `now()` | Thời điểm cập nhật |

Quan hệ:

- Nhiều `charger_heartbeats` thuộc một `chargers`.
- Không cho xóa charger nếu còn heartbeat tham chiếu do `DeleteBehavior.Restrict`.

## 9. Bảng `charging_sessions`

Lưu phiên sạc của người dùng tại một trụ sạc.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh phiên sạc |
| `user_id` | `uuid` | Có | Index | Người dùng tạo phiên sạc |
| `charger_id` | `uuid` | Có | FK -> `chargers.id`, Index | Trụ sạc được sử dụng |
| `state` | `varchar(50)` | Có | Default `CREATED` | Trạng thái phiên sạc |
| `start_at` | `timestamptz` | Không |  | Thời điểm bắt đầu sạc |
| `end_at` | `timestamptz` | Không |  | Thời điểm kết thúc sạc |
| `energy_kwh` | `numeric(12,6)` | Có | Default `0` | Tổng điện năng tính tiền, đơn vị kWh |
| `cost` | `numeric(12,2)` | Có | Default `0` | Chi phí hiện tại hoặc cuối cùng |
| `last_energy_wh_total` | `numeric(18,3)` | Không |  | Tổng Wh gần nhất từ thiết bị để tính delta |
| `target_amount` | `numeric(12,2)` | Không |  | Số tiền mục tiêu nếu người dùng sạc theo số tiền |
| `currency` | `varchar(10)` | Có | Default `VND` | Tiền tệ |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không | Default `now()` | Thời điểm cập nhật |

Quan hệ:

- Nhiều `charging_sessions` dùng một `chargers`.
- Một `charging_sessions` có tối đa một `invoices`.
- Một `charging_sessions` có nhiều `charging_telemetry`.
- Một `charging_sessions` có nhiều `charger_commands`.
- Cột `user_id` đang được lưu và index, nhưng cấu hình hiện tại chưa khai báo navigation FK rõ ràng tới `users`.

## 10. Bảng `charging_telemetry`

Lưu dữ liệu đo đạc trong quá trình sạc.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `bigint` | Có | PK, identity | Định danh telemetry |
| `charger_id` | `uuid` | Có | FK -> `chargers.id`, Index cùng `ts` | Trụ gửi dữ liệu |
| `session_id` | `uuid` | Có | FK -> `charging_sessions.id`, Index | Phiên sạc liên quan |
| `ts` | `timestamptz` | Có | Index cùng `charger_id` | Thời điểm đo |
| `voltage` | `numeric(12,3)` | Không |  | Điện áp |
| `current` | `numeric(12,3)` | Không |  | Dòng điện |
| `power_w` | `numeric(18,3)` | Không |  | Công suất, đơn vị W |
| `energy_wh_total` | `numeric(18,3)` | Có |  | Tổng Wh tích lũy từ thiết bị |
| `temperature_c` | `numeric(12,3)` | Không |  | Nhiệt độ, độ C |
| `payload_json` | `text` | Không |  | Payload gốc từ thiết bị |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không | Default `now()` | Thời điểm cập nhật |

Quan hệ:

- Nhiều `charging_telemetry` thuộc một `chargers`.
- Nhiều `charging_telemetry` thuộc một `charging_sessions`.
- Không cho xóa charger hoặc session nếu còn telemetry tham chiếu do `DeleteBehavior.Restrict`.

## 11. Bảng `charger_commands`

Lưu lệnh điều khiển gửi xuống trụ sạc.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh lệnh |
| `charger_id` | `uuid` | Có | FK -> `chargers.id`, Index | Trụ nhận lệnh |
| `session_id` | `uuid` | Có | FK -> `charging_sessions.id`, Index | Phiên sạc liên quan |
| `type` | `varchar(50)` | Có |  | Loại lệnh theo enum `CommandType` |
| `status` | `varchar(50)` | Có | Index cùng `charger_id` | Trạng thái xử lý lệnh |
| `requested_at` | `timestamptz` | Có | Default `now()` | Thời điểm yêu cầu lệnh |
| `acked_at` | `timestamptz` | Không |  | Thời điểm thiết bị xác nhận |
| `failed_at` | `timestamptz` | Không |  | Thời điểm lệnh thất bại |
| `request_payload` | `text` | Không |  | Payload gửi đi |
| `response_payload` | `text` | Không |  | Payload phản hồi |
| `error_message` | `text` | Không |  | Thông tin lỗi |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không | Default `now()` | Thời điểm cập nhật |

Quan hệ:

- Nhiều `charger_commands` thuộc một `chargers`.
- Nhiều `charger_commands` thuộc một `charging_sessions`.
- Không cho xóa charger hoặc session nếu còn command tham chiếu do `DeleteBehavior.Restrict`.

## 12. Bảng `invoices`

Lưu hóa đơn phát sinh từ phiên sạc.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh hóa đơn |
| `session_id` | `uuid` | Có | FK -> `charging_sessions.id`, Unique | Phiên sạc được lập hóa đơn |
| `user_id` | `uuid` | Có |  | Người dùng cần thanh toán |
| `original_amount` | `numeric(12,2)` | Có |  | Số tiền gốc trước khi áp dụng voucher, dữ liệu cũ được backfill bằng `amount` |
| `discount_amount` | `numeric(12,2)` | Có | Default `0` | Số tiền được giảm bởi voucher |
| `amount` | `numeric(12,2)` | Có |  | Số tiền cuối cùng user phải thanh toán sau khi trừ `discount_amount` |
| `currency` | `varchar(10)` | Có | Default `VND` | Tiền tệ |
| `status` | `varchar(50)` | Có | Default `UNPAID` | Trạng thái hóa đơn |
| `paid_at` | `timestamptz` | Không |  | Thời điểm thanh toán |
| `user_voucher_id` | `uuid` | Không | FK -> `user_vouchers.id` | Voucher được áp dụng cho hóa đơn |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không | Default `now()` | Thời điểm cập nhật |

Quan hệ:

- Một `invoices` thuộc đúng một `charging_sessions`.
- Một `charging_sessions` có tối đa một `invoices`.
- Một `invoices` có thể áp dụng một `user_vouchers`; khi voucher bị xóa thì `user_voucher_id` được set null.
- Cột `user_id` đang được lưu nhưng cấu hình hiện tại chưa khai báo navigation FK rõ ràng tới `users`.

## 13. Bảng `PaymentTransactions`

Lưu giao dịch với cổng thanh toán, ví dụ VNPay.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `Id` | `uuid` | Có | PK | Định danh giao dịch |
| `UserId` | `uuid` | Có | FK -> `users.id`, Index | Người dùng thực hiện giao dịch |
| `Amount` | `numeric(18,2)` | Có |  | Số tiền giao dịch |
| `Currency` | `varchar(10)` | Có |  | Tiền tệ, mặc định trong entity là `VND` |
| `Provider` | `varchar(50)` | Có |  | Nhà cung cấp thanh toán, mặc định trong entity là `VNPAY` |
| `ProviderTransactionId` | `varchar(100)` | Không |  | Mã giao dịch từ nhà cung cấp |
| `Status` | `integer` | Có |  | Trạng thái giao dịch theo enum `PaymentStatus` |
| `Type` | `integer` | Có |  | Loại giao dịch theo enum `PaymentType` |
| `TargetId` | `uuid` | Không |  | Id đối tượng liên quan, ví dụ `InvoiceId` khi thanh toán hóa đơn |
| `Description` | `varchar(500)` | Không |  | Mô tả giao dịch |
| `CreatedAt` | `timestamp with time zone` | Có |  | Thời điểm tạo |
| `UpdatedAt` | `timestamp with time zone` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Nhiều `PaymentTransactions` thuộc một `users`.
- Không cho xóa user nếu còn payment transaction tham chiếu do `DeleteBehavior.Restrict`.
- `TargetId` là liên kết logic, chưa được khai báo FK trong EF.

## 14. Bảng `Wallets`

Lưu số dư ví của người dùng.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `Id` | `uuid` | Có | PK | Định danh ví |
| `UserId` | `uuid` | Có | FK -> `users.id`, Unique | Người sở hữu ví |
| `Balance` | `numeric(18,2)` | Có | Default `0` | Số dư hiện tại |
| `xmin` | `xid` | Có | Row version, concurrency token | Version dùng chống ghi đè khi cập nhật đồng thời |
| `CreatedAt` | `timestamp with time zone` | Có |  | Thời điểm tạo |
| `UpdatedAt` | `timestamp with time zone` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Một `users` có một `Wallets`.
- Một `Wallets` có nhiều `WalletTransactions`.
- Không cho xóa user nếu còn wallet tham chiếu do `DeleteBehavior.Restrict`.

## 15. Bảng `WalletTransactions`

Lưu lịch sử biến động số dư ví.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `Id` | `uuid` | Có | PK | Định danh giao dịch ví |
| `WalletId` | `uuid` | Có | FK -> `Wallets.Id`, Index | Ví phát sinh giao dịch |
| `Amount` | `numeric(18,2)` | Có |  | Số tiền biến động. Dương khi nạp/hoàn, âm khi thanh toán/trừ phí |
| `TxType` | `integer` | Có |  | Loại giao dịch ví theo enum `WalletTxType` |
| `ReferenceId` | `varchar(100)` | Không |  | Id tham chiếu, ví dụ hóa đơn hoặc giao dịch cổng thanh toán |
| `Description` | `varchar(500)` | Không |  | Mô tả giao dịch |
| `CreatedAt` | `timestamp with time zone` | Có |  | Thời điểm tạo |
| `UpdatedAt` | `timestamp with time zone` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Nhiều `WalletTransactions` thuộc một `Wallets`.
- Khi xóa wallet, wallet transaction liên quan bị xóa theo cascade.

## 16. Bảng `bookings`

Lưu đặt chỗ trụ sạc trước khi bắt đầu sạc.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh booking |
| `user_id` | `uuid` | Có | FK -> `users.id`, Index cùng `status` | Người đặt chỗ |
| `charger_id` | `uuid` | Có | FK -> `chargers.id`, Index cùng `status` | Trụ được đặt |
| `start_time` | `timestamptz` | Có |  | Thời điểm tạo booking, dùng để tính timeout |
| `expiry_time` | `timestamptz` | Có |  | Thời điểm hết hạn check-in |
| `booking_fee` | `numeric(12,2)` | Có |  | Phí giữ chỗ đã trừ từ ví |
| `distance_km` | `double precision` | Có |  | Khoảng cách từ user tới trụ tại thời điểm đặt |
| `status` | `varchar(50)` | Có | Default `Pending` | Trạng thái booking |
| `booking_code` | `varchar(50)` | Có | Unique | Mã booking hiển thị cho người dùng |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không | Default `now()` | Thời điểm cập nhật |

Quan hệ:

- Nhiều `bookings` thuộc một `users`.
- Nhiều `bookings` thuộc một `chargers`.
- Không cho xóa user hoặc charger nếu còn booking tham chiếu do `DeleteBehavior.Restrict`.

## 17. Bảng `notifications`

Lưu thông báo gửi cho người dùng.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh thông báo |
| `user_id` | `uuid` | Có | FK -> `users.id`, Index | Người nhận thông báo |
| `title` | `varchar(255)` | Có |  | Tiêu đề thông báo |
| `body` | `text` | Có |  | Nội dung thông báo |
| `type` | `varchar(50)` | Có |  | Loại thông báo theo enum `NotificationType` |
| `data` | `jsonb` | Không |  | Dữ liệu bổ sung dạng JSON |
| `is_sent` | `boolean` | Có | Default `false`, Index cùng `scheduled_at` | Đã gửi push notification hay chưa |
| `scheduled_at` | `timestamp with time zone` | Không | Index cùng `is_sent` | Thời điểm hẹn gửi |
| `sent_at` | `timestamp with time zone` | Không |  | Thời điểm gửi thực tế |
| `is_read` | `boolean` | Có | Default `false` | Người dùng đã đọc hay chưa |
| `read_at` | `timestamp with time zone` | Không |  | Thời điểm đọc |
| `created_at` | `timestamp with time zone` | Có |  | Thời điểm tạo |
| `updated_at` | `timestamp with time zone` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Nhiều `notifications` thuộc một `users`.
- Khi xóa user, notification liên quan bị xóa theo cascade.

## 18. Bảng `membership_tiers`

Cấu hình các hạng thành viên và quyền lợi tương ứng.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh hạng thành viên |
| `code` | `varchar(50)` | Có | Unique | Mã hạng, ví dụ `BRONZE`, `SILVER`, `GOLD`, `PLATINUM` |
| `name` | `varchar(100)` | Có |  | Tên hiển thị |
| `level` | `integer` | Có | Unique | Cấp độ hạng, số càng lớn hạng càng cao |
| `min_lifetime_points` | `integer` | Có |  | Tổng điểm tích lũy tối thiểu để đạt hạng |
| `point_multiplier` | `numeric(5,2)` | Có | Default `1` | Hệ số nhân điểm khi cộng điểm |
| `charging_discount_percent` | `numeric(5,2)` | Có | Default `0` | Phần trăm giảm giá sạc theo hạng |
| `booking_discount_percent` | `numeric(5,2)` | Có | Default `0` | Phần trăm giảm phí đặt chỗ theo hạng |
| `priority_booking` | `boolean` | Có | Default `false` | Có quyền ưu tiên booking hay không |
| `benefit_description` | `text` | Không |  | Mô tả quyền lợi |
| `is_active` | `boolean` | Có | Default `true` | Hạng còn hoạt động |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không |  | Thời điểm cập nhật |

Dữ liệu seed mặc định:

| Code | Level | Điểm yêu cầu | Hệ số điểm |
|---|---:|---:|---:|
| `BRONZE` | 1 | 0 | 1.00 |
| `SILVER` | 2 | 50000 | 1.10 |
| `GOLD` | 3 | 200000 | 1.25 |
| `PLATINUM` | 4 | 500000 | 1.50 |

Quan hệ:

- Một `membership_tiers` có nhiều `user_memberships`.
- Một `membership_tiers` có thể là hạng tối thiểu của nhiều `voucher_exchange_options`.

## 19. Bảng `user_memberships`

Lưu trạng thái membership và số dư điểm hiện tại của user.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh membership của user |
| `user_id` | `uuid` | Có | FK -> `users.id`, Unique | User sở hữu membership |
| `tier_id` | `uuid` | Có | FK -> `membership_tiers.id` | Hạng hiện tại |
| `current_points` | `integer` | Có | Default `0` | Điểm hiện còn để đổi voucher |
| `lifetime_points` | `integer` | Có | Default `0` | Tổng điểm tích lũy dùng để xét hạng |
| `redeemed_points` | `integer` | Có | Default `0` | Tổng điểm đã dùng để đổi voucher |
| `expired_points` | `integer` | Có | Default `0` | Tổng điểm đã hết hạn |
| `last_earned_points_at` | `timestamptz` | Không |  | Lần cộng điểm gần nhất |
| `tier_achieved_at` | `timestamptz` | Không |  | Thời điểm đạt hạng hiện tại |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Mỗi `users` có tối đa một `user_memberships`; khi xóa user thì membership bị xóa theo cascade.
- Một `user_memberships` có nhiều `point_transactions`.

## 20. Bảng `point_transactions`

Lưu lịch sử biến động điểm để audit mọi lần cộng, trừ, đổi, hết hạn hoặc chỉnh điểm.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh giao dịch điểm |
| `user_id` | `uuid` | Có | FK -> `users.id`, Index cùng `created_at` | User phát sinh giao dịch |
| `membership_id` | `uuid` | Có | FK -> `user_memberships.id` | Membership tại thời điểm giao dịch |
| `type` | `varchar(50)` | Có |  | Loại giao dịch theo enum `PointTransactionType` |
| `points` | `integer` | Có |  | Số điểm tăng/giảm, dương khi cộng và âm khi trừ |
| `balance_after` | `integer` | Có |  | Số dư điểm sau giao dịch |
| `source_type` | `varchar(50)` | Có |  | Nguồn phát sinh theo enum `PointSourceType` |
| `source_id` | `uuid` | Không | Index cùng `source_type` | Id đối tượng nguồn, ví dụ invoice hoặc redemption |
| `description` | `varchar(500)` | Không |  | Mô tả giao dịch |
| `expired_at` | `timestamptz` | Không |  | Thời điểm hết hạn điểm nếu có |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |

Quan hệ:

- Nhiều `point_transactions` thuộc một `users`.
- Nhiều `point_transactions` thuộc một `user_memberships`.

## 21. Bảng `voucher_templates`

Mẫu voucher gốc do admin cấu hình. Template không thuộc user cụ thể, mà được dùng để phát voucher hoặc đổi điểm.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh mẫu voucher |
| `code` | `varchar(50)` | Có | Unique | Mã template nội bộ |
| `name` | `varchar(255)` | Có |  | Tên voucher |
| `description` | `text` | Không |  | Mô tả voucher |
| `discount_type` | `varchar(50)` | Có |  | Kiểu giảm theo enum `VoucherDiscountType` |
| `discount_value` | `numeric(12,2)` | Có |  | Giá trị giảm |
| `max_discount_amount` | `numeric(12,2)` | Không |  | Số tiền giảm tối đa khi voucher giảm theo phần trăm |
| `min_invoice_amount` | `numeric(12,2)` | Không |  | Giá trị hóa đơn tối thiểu để áp dụng |
| `applicable_type` | `varchar(50)` | Có |  | Phạm vi áp dụng theo enum `VoucherApplicableType` |
| `usage_limit` | `integer` | Không |  | Tổng lượt dùng tối đa của template |
| `used_count` | `integer` | Có | Default `0` | Số lượt đã dùng |
| `is_active` | `boolean` | Có | Default `true` | Template còn hoạt động |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Một `voucher_templates` có nhiều `user_vouchers`.
- Một `voucher_templates` có nhiều `voucher_exchange_options`.
- Một `voucher_templates` có nhiều `voucher_campaigns`.

## 22. Bảng `voucher_campaigns`

Lưu chiến dịch phát voucher cho một user, danh sách user, toàn bộ user hoặc theo hạng membership.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh chiến dịch |
| `voucher_template_id` | `uuid` | Có | FK -> `voucher_templates.id`, Index | Template dùng để phát voucher |
| `name` | `varchar(255)` | Có |  | Tên chiến dịch |
| `audience_type` | `varchar(50)` | Có |  | Nhóm nhận theo enum `VoucherCampaignAudienceType` |
| `audience_config_json` | `text` | Không |  | Cấu hình đối tượng nhận dạng JSON, ví dụ danh sách user hoặc tier |
| `shared_voucher_code` | `varchar(100)` | Có | Index | Mã voucher dùng chung cho chiến dịch nếu `use_shared_code = true` |
| `use_shared_code` | `boolean` | Có | Default `true` | Dùng chung một mã cho nhóm/all/rank hay sinh mã riêng từng user |
| `issued_from` | `varchar(50)` | Có |  | Nguồn phát voucher theo enum `VoucherIssuedFrom` |
| `expired_at` | `timestamptz` | Không |  | Hạn sử dụng của voucher phát ra |
| `total_target_users` | `integer` | Có | Default `0` | Tổng số user nằm trong tập nhận |
| `issued_count` | `integer` | Có | Default `0` | Số voucher phát thành công |
| `skipped_count` | `integer` | Có | Default `0` | Số user bị bỏ qua, ví dụ đã có cùng mã voucher |
| `status` | `varchar(50)` | Có | Index cùng `created_at` | Trạng thái chiến dịch theo enum `VoucherCampaignStatus` |
| `created_by_user_id` | `uuid` | Không | FK -> `users.id`, Index | Admin tạo chiến dịch |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |
| `updated_at` | `timestamptz` | Không |  | Thời điểm cập nhật |

Quan hệ:

- Một `voucher_campaigns` phát ra nhiều `user_vouchers`.
- Khi hủy chiến dịch, các voucher còn `AVAILABLE` được chuyển sang `CANCELLED`; voucher đã `USED` được giữ nguyên.
- `ONE_USER` luôn sinh mã riêng cho user. Các chiến dịch nhóm/toàn bộ/theo hạng có thể dùng chung một mã.

## 23. Bảng `user_vouchers`

Voucher thực tế user sở hữu. Đây là bản ghi được validate khi user áp dụng voucher vào hóa đơn.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh voucher của user |
| `user_id` | `uuid` | Có | FK -> `users.id`, Index cùng `status`, Unique cùng `voucher_code` | User sở hữu voucher |
| `voucher_template_id` | `uuid` | Có | FK -> `voucher_templates.id` | Template gốc |
| `campaign_id` | `uuid` | Không | FK -> `voucher_campaigns.id` | Chiến dịch phát voucher nếu có |
| `voucher_code` | `varchar(100)` | Có | Index; Unique cùng `user_id` | Mã voucher thực tế |
| `status` | `varchar(50)` | Có |  | Trạng thái theo enum `UserVoucherStatus` |
| `issued_from` | `varchar(50)` | Có |  | Nguồn phát theo enum `VoucherIssuedFrom` |
| `expired_at` | `timestamptz` | Không |  | Hạn sử dụng |
| `used_at` | `timestamptz` | Không |  | Thời điểm sử dụng |
| `invoice_id` | `uuid` | Không | FK -> `invoices.id` | Hóa đơn đã dùng voucher |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |

Quan hệ:

- Nhiều `user_vouchers` thuộc một `users`.
- Nhiều `user_vouchers` sinh từ một `voucher_templates`.
- Nhiều `user_vouchers` có thể thuộc một `voucher_campaigns`.
- Mã voucher không unique toàn hệ thống; ràng buộc unique nằm trên cặp `(user_id, voucher_code)` để chiến dịch nhóm/toàn bộ có thể dùng chung mã cho nhiều user.

## 24. Bảng `voucher_exchange_options`

Danh sách gói đổi điểm lấy voucher để user redeem.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh gói đổi |
| `voucher_template_id` | `uuid` | Có | FK -> `voucher_templates.id` | Template voucher nhận được khi đổi |
| `name` | `varchar(255)` | Có |  | Tên gói đổi |
| `points_required` | `integer` | Có |  | Số điểm cần để đổi |
| `quantity_limit` | `integer` | Không |  | Tổng số lượt đổi tối đa |
| `redeemed_count` | `integer` | Có | Default `0` | Số lượt đã đổi |
| `required_tier_id` | `uuid` | Không | FK -> `membership_tiers.id` | Hạng tối thiểu để được đổi |
| `valid_days` | `integer` | Có | Default `30` | Số ngày hiệu lực của voucher sau khi đổi |
| `is_active` | `boolean` | Có | Default `true` | Gói đổi còn hoạt động |
| `start_at` | `timestamptz` | Không |  | Thời điểm bắt đầu cho phép đổi |
| `end_at` | `timestamptz` | Không |  | Thời điểm kết thúc |
| `created_at` | `timestamptz` | Có | Default `now()` | Thời điểm tạo |

Quan hệ:

- Một `voucher_exchange_options` thuộc một `voucher_templates`.
- Một `voucher_exchange_options` có thể yêu cầu một `membership_tiers` tối thiểu.
- Một `voucher_exchange_options` có nhiều `voucher_redemptions`.

## 25. Bảng `voucher_redemptions`

Lịch sử user đổi điểm lấy voucher.

| Cột | Kiểu dữ liệu | Bắt buộc | Khóa/Ràng buộc | Mô tả |
|---|---|---|---|---|
| `id` | `uuid` | Có | PK | Định danh lượt đổi voucher |
| `user_id` | `uuid` | Có | FK -> `users.id`, Index cùng `redeemed_at` | User thực hiện đổi |
| `exchange_option_id` | `uuid` | Có | FK -> `voucher_exchange_options.id` | Gói đổi được chọn |
| `user_voucher_id` | `uuid` | Không | FK -> `user_vouchers.id`, Unique | Voucher được sinh ra sau khi đổi |
| `points_used` | `integer` | Có |  | Số điểm đã dùng |
| `status` | `varchar(50)` | Có |  | Trạng thái theo enum `VoucherRedemptionStatus` |
| `redeemed_at` | `timestamptz` | Có | Default `now()` | Thời điểm đổi |

Quan hệ:

- Nhiều `voucher_redemptions` thuộc một `users`.
- Nhiều `voucher_redemptions` thuộc một `voucher_exchange_options`.
- Một `voucher_redemptions` liên kết tối đa một `user_vouchers`.

## Tổng hợp quan hệ để vẽ ERD

| Quan hệ | Bội số | FK | Hành vi khi xóa |
|---|---|---|---|
| `vehicle_models` -> `users` | 1 - N | `users.vehicle_model_id` | Set null |
| `users` -> `user_roles` | 1 - N | `user_roles.user_id` | Cascade |
| `users` -> `otp_requests` | 1 - N | `otp_requests.user_id` | Cascade |
| `users` -> `user_devices` | 1 - N | `user_devices.user_id` | Cascade |
| `users` -> `notifications` | 1 - N | `notifications.user_id` | Cascade |
| `users` -> `Wallets` | 1 - 1 | `Wallets.UserId` | Restrict |
| `users` -> `PaymentTransactions` | 1 - N | `PaymentTransactions.UserId` | Restrict |
| `users` -> `bookings` | 1 - N | `bookings.user_id` | Restrict |
| `stations` -> `chargers` | 1 - N | `chargers.station_id` | Restrict |
| `chargers` -> `charger_heartbeats` | 1 - N | `charger_heartbeats.charger_id` | Restrict |
| `chargers` -> `charging_sessions` | 1 - N | `charging_sessions.charger_id` | Restrict |
| `chargers` -> `charging_telemetry` | 1 - N | `charging_telemetry.charger_id` | Restrict |
| `chargers` -> `charger_commands` | 1 - N | `charger_commands.charger_id` | Restrict |
| `chargers` -> `bookings` | 1 - N | `bookings.charger_id` | Restrict |
| `charging_sessions` -> `charging_telemetry` | 1 - N | `charging_telemetry.session_id` | Restrict |
| `charging_sessions` -> `charger_commands` | 1 - N | `charger_commands.session_id` | Restrict |
| `charging_sessions` -> `invoices` | 1 - 0..1 | `invoices.session_id` | Restrict |
| `user_vouchers` -> `invoices` | 1 - N | `invoices.user_voucher_id` | Set null |
| `Wallets` -> `WalletTransactions` | 1 - N | `WalletTransactions.WalletId` | Cascade |
| `membership_tiers` -> `user_memberships` | 1 - N | `user_memberships.tier_id` | Restrict |
| `users` -> `user_memberships` | 1 - 0..1 | `user_memberships.user_id` | Cascade |
| `users` -> `point_transactions` | 1 - N | `point_transactions.user_id` | Cascade |
| `user_memberships` -> `point_transactions` | 1 - N | `point_transactions.membership_id` | Cascade |
| `voucher_templates` -> `voucher_campaigns` | 1 - N | `voucher_campaigns.voucher_template_id` | Restrict |
| `users` -> `voucher_campaigns` | 1 - N | `voucher_campaigns.created_by_user_id` | Set null |
| `voucher_templates` -> `user_vouchers` | 1 - N | `user_vouchers.voucher_template_id` | Restrict |
| `voucher_campaigns` -> `user_vouchers` | 1 - N | `user_vouchers.campaign_id` | Set null |
| `users` -> `user_vouchers` | 1 - N | `user_vouchers.user_id` | Cascade |
| `invoices` -> `user_vouchers` | 1 - N | `user_vouchers.invoice_id` | Set null |
| `voucher_templates` -> `voucher_exchange_options` | 1 - N | `voucher_exchange_options.voucher_template_id` | Restrict |
| `membership_tiers` -> `voucher_exchange_options` | 1 - N | `voucher_exchange_options.required_tier_id` | Restrict |
| `voucher_exchange_options` -> `voucher_redemptions` | 1 - N | `voucher_redemptions.exchange_option_id` | Restrict |
| `users` -> `voucher_redemptions` | 1 - N | `voucher_redemptions.user_id` | Cascade |
| `user_vouchers` -> `voucher_redemptions` | 1 - 0..1 | `voucher_redemptions.user_voucher_id` | Restrict |

## Mermaid ERD tham khảo

```mermaid
erDiagram
    vehicle_models ||--o{ users : "selected_by"
    users ||--o{ user_roles : "has"
    users ||--o{ otp_requests : "requests"
    users ||--o{ user_devices : "uses"
    users ||--o{ notifications : "receives"
    users ||--|| Wallets : "owns"
    users ||--o{ PaymentTransactions : "makes"
    users ||--o{ bookings : "creates"

    stations ||--o{ chargers : "contains"
    chargers ||--o{ charger_heartbeats : "reports"
    chargers ||--o{ charging_sessions : "serves"
    chargers ||--o{ charging_telemetry : "emits"
    chargers ||--o{ charger_commands : "receives"
    chargers ||--o{ bookings : "reserved_by"

    charging_sessions ||--o{ charging_telemetry : "has"
    charging_sessions ||--o{ charger_commands : "has"
    charging_sessions ||--o| invoices : "generates"

    Wallets ||--o{ WalletTransactions : "has"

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
```

## Ghi chú nghiệp vụ về luồng trạng thái

- Khi người dùng đặt chỗ thành công, `bookings.status` thường là `Pending` và `chargers.status` chuyển sang `RESERVED`.
- Khi booking bị hủy hoặc hết hạn, `bookings.status` chuyển sang `Cancelled`; nếu trụ đang `RESERVED` thì có thể trả về `AVAILABLE`.
- Khi phiên sạc bắt đầu, `charging_sessions.state` chuyển từ `CREATED` sang `RUNNING`, đồng thời `chargers.status` chuyển sang `OCCUPIED`.
- Khi phiên sạc tạm dừng, `charging_sessions.state` là `PAUSED`.
- Khi dừng sạc, `charging_sessions.state` có thể sang `STOPPED`, sau đó chốt hóa đơn và chuyển sang `BILLED`.
- Khi hóa đơn được thanh toán thành công, `invoices.status` chuyển sang `PAID`, `charging_sessions.state` chuyển sang `COMPLETE`.
- Nếu hóa đơn có voucher, `invoices.original_amount` lưu số tiền trước giảm, `discount_amount` lưu số tiền được giảm, và `amount` là số tiền thực trả cuối cùng.
- Khi thanh toán hóa đơn thành công, voucher đã áp dụng được chuyển sang `USED`; điểm thưởng chỉ tính trên số tiền thực trả sau giảm.
- Công thức điểm hiện tại: `base_points = floor(amount / 1000) * 10`, sau đó nhân với `membership_tiers.point_multiplier`.
- `user_memberships.current_points` là điểm còn có thể đổi voucher; `lifetime_points` dùng xét hạng; mọi biến động điểm phải ghi vào `point_transactions`.
- Khi user đổi điểm lấy voucher, hệ thống trừ `current_points`, tăng `redeemed_points`, tạo `user_vouchers`, tạo `voucher_redemptions`, và ghi `point_transactions` loại `REDEEM`.
- `voucher_templates` là mẫu cấu hình gốc, chưa thuộc user nào. `user_vouchers` là voucher thực tế user sở hữu và được dùng để validate khi thanh toán.
- Khi admin phát voucher cho `ONE_USER`, hệ thống sinh mã riêng cho user đó. Khi phát cho nhóm, toàn bộ user hoặc theo rank, hệ thống có thể dùng chung một mã cho nhiều user vì ràng buộc unique nằm trên `(user_id, voucher_code)`.
- `voucher_campaigns` dùng để quản lý chiến dịch phát voucher hàng loạt. Khi hủy chiến dịch, các voucher còn `AVAILABLE` bị chuyển sang `CANCELLED`, voucher đã `USED` không bị hoàn tác.
- Nếu trụ mất heartbeat, hệ thống có thể chuyển `chargers.status` sang `OFFLINE`.
- Nếu thiết bị báo lỗi, hệ thống có thể chuyển `chargers.status` sang `FAULT`.
