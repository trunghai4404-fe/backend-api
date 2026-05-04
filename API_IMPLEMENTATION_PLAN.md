# Smart Charging Backend - Kế hoạch Triển khai API

Tài liệu này tổng hợp lại toàn bộ API đang có (cập nhật mới nhất), chức năng của từng API và tiến độ của dự án.

Ngày cập nhật: 2026-05-04.

## 1) Tổng quan tiến độ hiện tại

- Trạng thái tổng thể: Đang ở mức **MVP Core Charging**, đang trong quá trình tích hợp đầy đủ các luồng thanh toán (Payment/Wallet).
- Đã hoàn thành hệ thống cốt lõi (Auth, CRUD thiết bị, quy trình Phiên sạc).
- Đã hoàn thành API Wallets (Ví nội bộ) và API Thanh toán Invoices, kèm theo tích hợp IPN từ VNPAY. Heartbeat tracking cho trạm sạc qua admin dashboard cũng đã được hoàn thiện.
- Chưa hoàn thành: Thông báo (Notifications/FCM) cho Mobile Devices của người dùng. Cần cải thiện phân chia authorization chính xác hơn trên Charging Sessions cho user.

---

## 2) Danh sách & Chức năng các API hiện có

Dưới đây là tổng hợp tất cả các API đang hoạt động (đã có controller trên backend).

### 2.1 Auth (Xác thực và phân quyền) `[AuthController]`

- `POST /api/v1/auth/register`: Đăng ký tài khoản người dùng mới.
- `POST /api/v1/auth/request-otp`: Yêu cầu gửi mã OTP để xác thực tài khoản.
- `POST /api/v1/auth/verify-otp`: Xác nhận mã OTP để kích hoạt hoặc hoàn thành đăng ký.
- `POST /api/v1/auth/login`: Đăng nhập, trả về Access Token.
- `POST /api/v1/auth/change-password`: Thay đổi mật khẩu người dùng đang đăng nhập (Requre Auth).
- `POST /api/v1/auth/forgot-password/request-otp`: Yêu cầu lấy OTP qua email/SĐT khi quên mật khẩu.
- `POST /api/v1/auth/forgot-password/confirm`: Xác nhận mã OTP để lấy lại mật khẩu và đặt mật khẩu mới.

### 2.2 Users (Người dùng) `[UsersController]`

- `GET /api/v1/users/me`: Lấy cấu hình và thông tin cá nhân của người dùng đang đăng nhập.
- `PUT /api/v1/users/me`: Yêu cầu cập nhật thông tin cá nhân.
- `POST /api/v1/users/me/verify-email-change`: Xác minh mã code OTP khi thực hiện đổi email.
- `POST /api/v1/users/me/verify-phone-change`: Xác minh mã code OTP khi đổi số điện thoại liên lạc.
- `GET /api/v1/users/me/charging-sessions`: Tra cứu danh sách các phiên sạc của người dùng hiện tại (có phân trang, lọc theo `state`, `from`, `to`).

### 2.3 Wallets (Ví điện tử) `[WalletsController]`

- `GET /api/v1/wallets/me`: Lấy thông tin số dư ví hiện tại của người dùng.
- `GET /api/v1/wallets/me/transactions`: Lịch sử các giao dịch phát sinh của ví người dùng.
- `POST /api/v1/wallets/me/topup`: Khởi tạo yêu cầu nạp tiền vào ví nội bộ.
- `POST /api/v1/wallets/me/topup/vnpay`: Tạo URL điều hướng tới cổng thanh toán VNPAY nạp tiền vào ví.

### 2.4 Stations (Trạm sạc - Public) `[StationsController]`

- `GET /api/v1/stations`: Lấy danh sách các trạm sạc hiển thị cho người dùng (có phân trang, search).
- `GET /api/v1/stations/nearby`: Tìm trạm sạc hoạt động gần nhất dựa theo tọa độ (lat, lng) và bán kính (radiusKm).
- `GET /api/v1/stations/{id}`: Xem chi tiết một trạm sạc cụ thể để lấy thiết lập.

### 2.5 Chargers (Trụ sạc - Public) `[ChargersController]`

- `GET /api/v1/chargers/{id}`: Lấy thông tin chi tiết một trụ sạc và chi tiết của nó phục vụ thao tác của user.

### 2.6 Charging Sessions (Thao tác sạc) `[ChargingSessionsController]`

- `GET /api/v1/charging-sessions`: Truy vấn danh sách phiên hoạt động (Chỉ ADMIN, OPERATOR).
- `POST /api/v1/charging-sessions`: Tạo/Khởi tạo một phiên sạc mới trên hệ thống.
- `GET /api/v1/charging-sessions/{id}`: Lấy theo dõi chi tiết tình trạng phiên sạc.
- `POST /api/v1/charging-sessions/{id}/start`: Bắn yêu cầu phát lệnh điều khiển Bắt đầu sạc (`START`) tới thiết bị cấp điện.
- `POST /api/v1/charging-sessions/{id}/pause`: Bắn lệnh Tạm dừng sạc (`PAUSE`).
- `POST /api/v1/charging-sessions/{id}/resume`: Bắn lệnh Hoạt động sạc trở lại (`RESUME`).
- `POST /api/v1/charging-sessions/{id}/stop`: Phát lệnh Dừng sạc hẳn (`STOP`), kết nối invoice billing.

### 2.7 Invoices (Hóa đơn) `[InvoicesController]`

- `GET /api/v1/invoices`: Danh sách hóa đơn chi phí sạc mà người dùng cần trả hoặc đã trả.
- `GET /api/v1/invoices/{id}`: Thông tin chi tiết hóa đơn tiêu thụ điện.
- `POST /api/v1/invoices/{id}/pay`: Sử dụng ví điện tử nội bộ để xác nhận thanh toán hóa đơn sạc.
- `POST /api/v1/invoices/{id}/pay-vnpay`: Thực hiện thanh toán hóa đơn sạc trực tiếp qua VNPAY mà không thông qua Topup Ví.

### 2.8 Payments (Webhook Thanh toán) `[PaymentsController]`

- `GET /api/v1/payments/vnpay-ipn`: Server-to-server webhook IPN từ VNPAY để cập nhật trạng thái thanh toán.
- `GET /api/v1/payments/vnpay-return`: Redirect URL đồng bộ trả về Client khi luồng VNPAY kết thúc.

### 2.9 Devices Tracker (Giao tiếp cấp thiết bị IoT) `[DeviceChargersController]`

- `POST /api/v1/chargers/{chargerCode}/telemetry`: API push telemetry theo định kỳ từ thiết bị nhúng IoT vào server.
- `POST /api/v1/chargers/{chargerCode}/commands/{commandId}/ack`: API device phản hồi hoàn thành (ACK) khi có hiệu lệnh điều khiển từ API `ChargingSessions`.

### 2.10 Admin - Users `[AdminUsersController]`

- `GET /api/v1/admin/users`: Liệt kê user hệ thống.
- `GET /api/v1/admin/users/{id}`: Tra cứu thông tin người dùng.
- `PUT /api/v1/admin/users/{id}/status`: Khóa hoặc Mở khóa tài khoản người dùng.
- `GET /api/v1/admin/users/{id}/roles`: Tra cứu danh sách quyền (Roles) của user.
- `PUT /api/v1/admin/users/{id}/roles`: Gán quyền điều chỉnh (Admin, Operator, etc.) cho user.

### 2.11 Admin - Stations `[AdminStationsController]`

- `GET /api/v1/admin/stations`: Tra cứu / tìm kiếm trạm sạc trên toàn bộ hệ thống.
- `GET /api/v1/admin/stations/{id}`: Xem thông tin 1 trạm phục vụ thiết lập.
- `POST /api/v1/admin/stations`: Khởi tạo trạm sạc mới.
- `PUT /api/v1/admin/stations/{id}`: Thay đổi cấu hình của điểm sạc (địa chỉ, số điện thoại, tọa độ v.v...).
- `PUT /api/v1/admin/stations/{id}/status`: Đánh dấu vô hiệu hóa/hoạt động của điểm sạc.
- `DELETE /api/v1/admin/stations/{id}`: Loại bỏ vị trí trạm sạc khỏi hoạt động.

### 2.12 Admin - Chargers `[AdminChargersController]`

- `GET /api/v1/admin/chargers`: Quản lý danh sách các thiết bị/Tủ cấp sạc.
- `GET /api/v1/admin/chargers/monitoring`: Lấy Snapshot Dashboard trạng thái Realtime toàn bộ các tụ sạc (đang sạc, rỗi, online, offline).
- `GET /api/v1/admin/chargers/{id}`: Lấy chi tiết thông tin quản lý một trụ.
- `POST /api/v1/admin/chargers`: Thêm số code cấu hình tủ điện sạc vào hệ thống.
- `PUT /api/v1/admin/chargers/{id}`: Đổi cấu hình tên / giao thức tủ sạc.
- `PUT /api/v1/admin/chargers/{id}/status`: Bật/Tắt chế độ bảo trì thiết bị sạc.
- `GET /api/v1/admin/chargers/{id}/heartbeats`: Xem tracking Lịch sử Heartbeats (Ping network) từ thiết bị.
- `DELETE /api/v1/admin/chargers/{id}`: Hủy bỏ trụ sạc.

### 2.13 Admin - Invoices `[AdminInvoicesController]`

- `GET /api/v1/admin/invoices`: Dashboad tra cứu tổng thể hóa đơn do các trạm sạc sinh ra trong hệ thống.
- `GET /api/v1/admin/invoices/{id}`: Xác minh nội dung bill invoice chi tiết qua quyền Admin.

---

## 3) Tiến độ Schema / Database Dictionary Update

### 3.1 Business tables hoàn thiện

- `users`, `user_roles`, `otp_requests`
- `stations`, `chargers`, `charger_heartbeats`
- `charging_sessions`, `charging_telemetry`, `charger_commands`
- `invoices`, `payment_transactions`, `wallets`, `wallet_transactions`

### 3.2 Các cấu trúc còn thiếu

- Cần triển khai hạ tầng:
  - `user_devices`: Push Notification Identifier FCM tokens.
  - `notifications` & `user_notifications`: Table tracking In-app notifications box.

---

## 4) Checklist tracking nhanh theo Module Thực Tế

- [x] Auth APIs & User profile APIs cơ bản
- [x] Các API Admin (Users, Invoices, Chargers, Stations)
- [x] Danh sách Trạm sạc (Stations) & Định tuyến tìm Nearby (Geo)
- [x] Danh sách Thiết bị sạc công cộng & Monitoring
- [x] Lịch sử Heartbeat (Network health checks đối với IOT)
- [x] Phiên giao dịch sạc, Điều khiển lệnh sạc (Kèm start/stop/resume/target amount)
- [x] Thiết bị đầu cuối (Telemetry ingest + command ack + auto invoice từ MQTT path)
- [x] Wallets API & Payment Integration API (VNPAY IPN & Topup/Pay)
- [x] Fix lỗ hổng bảo mật: Thêm `[Authorize]` trên `ChargingSessionsController` thành công.
- [x] Đã thêm API End-User tra cứu danh sách phiên sạc của chính mình: `GET /api/v1/users/me/charging-sessions` (phân trang, filter `state`/`from`/`to`, userId enforce từ JWT).
- [x] Notification + user mobile devices bind token APIs (`POST /api/v1/users/me/devices` and `Notifications`).
- [ ] Thêm Role/Owner check rành mạch cho các Sessions Endpoints để user không trỏ lệnh điều khiển (`Start/Stop`) được râu ông nọ sang cằm bà kia (nếu id lộ) thông qua middleware service layer authorization.
