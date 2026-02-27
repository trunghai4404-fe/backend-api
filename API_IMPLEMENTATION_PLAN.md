# Smart Charging Backend - API Implementation Plan

Tài liệu này là backlog kỹ thuật để hoàn thành các API theo `smart_charging_database_dictionary.xlsx`, phù hợp kiến trúc:

- `Backend.Domain`
- `Backend.Application`
- `Backend.Infrastructure`
- `Backend.Api`

Ngày cập nhật: 2026-02-27.

## 1) Hiện trạng backend

Đã có sẵn (theo code hiện tại):

- `api/v1/auth/*` (register, request-otp, verify-otp, login, change-password, forgot-password)
- `api/v1/users/me/*` (get/update profile, verify email/phone change)
- `api/v1/admin/users/*` (list/get/update status/get roles/update roles)
- `api/v1/stations/*` + `api/v1/admin/stations/*` (public read + admin CRUD)
- `api/v1/chargers/{id}` + `api/v1/admin/chargers/*` (charger detail + admin CRUD)
- `api/v1/charging-sessions/*` (list/create/get/start/pause/resume/stop)
- `POST /api/v1/chargers/{chargerCode}/telemetry`
- `POST /api/v1/chargers/{chargerCode}/commands/{commandId}/ack`
- `Backend.Infrastructure`: Đã tích hợp `MqttWorker` (Background Service) để duy trì kết nối bền vững với Mosquitto Broker.
- `MQTT Topics`: Đã quy hoạch hệ thống Topic chuẩn cho thiết bị:
  - `chargers/+/heartbeat` (Sub): Cập nhật trạng thái Online/Offline.
  - `chargers/+/telemetry` (Sub): Thu thập dữ liệu điện năng realtime.
  - `chargers/+/commands` (Pub): Gửi lệnh điều khiển xuống ESP32.
  - `chargers/+/commands/ack` (Sub): Xác nhận thực thi lệnh để chốt phiên sạc/tạo hóa đơn.

Ghi nhận thêm:

- Đã có logic tạo `invoice` tự động khi `STOP` command được ACK thành công (trong `CommandService`).

Đánh giá nhanh Phase 1:

- Chưa hoàn tất 100%.
- Thiếu các API quan trọng: `GET /stations/{stationId}/chargers`, `GET /chargers/{chargerCode}/commands/pending`.
- Chưa có heartbeat API (`POST /chargers/{chargerCode}/heartbeat`, `GET /admin/chargers/{id}/heartbeats`).
- Một số yêu cầu hardening chưa khớp plan (ví dụ phân quyền owner/admin cho charging sessions, auth cho device endpoints).

## 2) Phạm vi bảng dữ liệu cần cover

Enums:

- `user_role`
- `station_status`
- `charger_status`
- `session_state`
- `invoice_status`
- `wallet_tx_type`
- `notify_type`
- `command_type`
- `command_status`

Business tables:

- `users`
- `user_roles`
- `otp_requests`
- `user_devices`
- `stations`
- `chargers`
- `charging_sessions`
- `charging_telemetry`
- `charger_commands`
- `invoices`
- `wallets`
- `wallet_transactions`
- `payment_transactions`
- `notifications`
- `user_notifications`
- `charger_heartbeats`

## 3) Quy ước API chung

- Base URL: `/api/v1`
- Auth: JWT Bearer
- Response envelope:
  - Success: `{ "success": true, "data": ... }` hoặc `{ "success": true, "message": "..." }`
  - Error: `{ "success": false, "error": { "code": "...", "message": "...", "details": ... } }`
- Pagination query:
  - `page` (default 1)
  - `pageSize` (default 20, max 100)
- Sort/filter:
  - query params theo từng module (`search`, `status`, `from`, `to`, ...)
- Datetime dùng ISO-8601 UTC (`timestamptz`)
- Idempotency khuyến nghị cho payment/topup: header `Idempotency-Key`

## 4) API backlog theo module

## 4.1 Auth + User Profile + Device

Bảng liên quan: `users`, `user_roles`, `otp_requests`, `user_devices`.

Đã có:

- `POST /auth/register`
- `POST /auth/request-otp`
- `POST /auth/verify-otp`
- `POST /auth/login`
- `POST /auth/change-password`
- `POST /auth/forgot-password/request-otp`
- `POST /auth/forgot-password/confirm`
- `GET /users/me`
- `PUT /users/me`
- `POST /users/me/verify-email-change`
- `POST /users/me/verify-phone-change`

Cần bổ sung:

- `GET /users/me/devices`
  - Role: `USER`
  - Đọc danh sách FCM token đã đăng ký của user
  - Tables: `user_devices`
- `POST /users/me/devices`
  - Role: `USER`
  - Đăng ký/cập nhật token FCM (`platform`, `fcmToken`)
  - Tables: `user_devices`
- `DELETE /users/me/devices/{id}`
  - Role: `USER`
  - Disable token theo `id`
  - Tables: `user_devices`
- `POST /users/me/devices/deactivate`
  - Role: `USER`
  - Deactivate theo `fcmToken` khi logout
  - Tables: `user_devices`

## 4.2 Stations

Bảng liên quan: `stations`.

Đã có:

- `GET /stations`
  - Public/User
  - Filter đang có: `search`, `status`, `page`, `pageSize`
- `GET /stations/{id}`
  - Public/User
- `GET /admin/stations`
  - Role: `ADMIN`/`OPERATOR`
- `GET /admin/stations/{id}`
  - Role: `ADMIN`/`OPERATOR`
- `POST /admin/stations`
  - Role: `ADMIN`/`OPERATOR`
- `PUT /admin/stations/{id}`
  - Role: `ADMIN`/`OPERATOR`
- `PUT /admin/stations/{id}/status`
  - Role: `ADMIN`/`OPERATOR`
- `DELETE /admin/stations/{id}`
  - Role: `ADMIN`/`OPERATOR` (hiện tại theo code)

Cần bổ sung/hoàn thiện:

- Mở rộng filter geo cho `GET /stations`: `lat`, `lng`, `radiusKm`.
- Bổ sung summary số charger trong response `GET /stations/{id}`.
- Nếu cần đúng matrix phân quyền ban đầu: tách riêng `DELETE /admin/stations/{id}` cho `ADMIN`.

Tables: `stations`.

## 4.3 Chargers + Heartbeat

Bảng liên quan: `chargers`, `charger_heartbeats`.

Đã có:

- `GET /chargers/{id}`
  - Public/User
  - Chi tiết charger, trạng thái, giá/kWh
- `GET /admin/chargers`
  - Role: `ADMIN`/`OPERATOR`
- `GET /admin/chargers/{id}`
  - Role: `ADMIN`/`OPERATOR`
- `POST /admin/chargers`
  - Role: `ADMIN`/`OPERATOR`
- `PUT /admin/chargers/{id}`
  - Role: `ADMIN`/`OPERATOR`
- `PUT /admin/chargers/{id}/status`
  - Role: `ADMIN`/`OPERATOR`
- `DELETE /admin/chargers/{id}`
  - Role: `ADMIN`/`OPERATOR`

Cần bổ sung:

- `GET /stations/{stationId}/chargers`
  - Public/User
  - Danh sách charger theo trạm (service/repository đã có, chưa map endpoint controller)
- `POST /chargers/{chargerCode}/heartbeat`
  - Device
  - Ghi `charger_heartbeats`, cập nhật `chargers.last_seen_at`
- `GET /admin/chargers/{id}/heartbeats`
  - Role: `ADMIN`/`OPERATOR`
  - Monitor online/offline

Tables: `chargers`, `charger_heartbeats`.

## 4.4 Charging Sessions + Telemetry + Commands

Bảng liên quan: `charging_sessions`, `charging_telemetry`, `charger_commands`.

Đã có:

User flow:

- `GET /charging-sessions`
  - Filter đang có: `userId`, `chargerId`, `state`, `from`, `to`, `page`, `pageSize`
- `POST /charging-sessions`
  - Tạo session (`chargerId`, optional `targetAmount`), validate charger available
- `GET /charging-sessions/{id}`
- `POST /charging-sessions/{id}/start`
  - Tạo command `START`
- `POST /charging-sessions/{id}/pause`
  - Tạo command `PAUSE`
- `POST /charging-sessions/{id}/resume`
  - Tạo command `RESUME`
- `POST /charging-sessions/{id}/stop`
  - Tạo command `STOP`

Device/integration flow:

- `POST /chargers/{chargerCode}/telemetry`
  - Lưu telemetry, tính `energy_kwh`, `cost`
- `POST /chargers/{chargerCode}/commands/{commandId}/ack`
  - Cập nhật status command: `ACKED`/`FAILED` + payload
- Logic đã có: khi ACK `STOP` thành công sẽ tạo `invoice` nếu chưa tồn tại và chuyển session sang `BILLED`

Cần bổ sung:

- `GET /users/me/charging-sessions` (alias riêng cho user history, nếu muốn giữ đúng design ban đầu)
- `GET /chargers/{chargerCode}/commands/pending`
  - Device pull command (khi chưa dùng MQTT push)
- `GET /admin/charging-sessions`
- `GET /admin/charging-sessions/{id}/telemetry`
- `GET /admin/charging-sessions/{id}/commands`
- Hoàn thiện authorization matrix owner/admin/operator đúng theo plan.

Tables: `charging_sessions`, `charging_telemetry`, `charger_commands`.

## 4.5 Billing + Wallet + Payment

Bảng liên quan: `invoices`, `wallets`, `wallet_transactions`, `payment_transactions`.

Invoice:

- `GET /users/me/invoices`
  - Role: `USER`
- `GET /invoices/{id}`
  - Role: owner user / `ADMIN`
- `GET /invoices/by-session/{sessionId}`
  - Role: owner user / `ADMIN`

Wallet:

- `GET /wallets/me`
  - Role: `USER`
  - Số dư ví
- `GET /wallets/me/transactions`
  - Role: `USER`
  - Lịch sử biến động ví
- `POST /wallets/me/topup`
  - Role: `USER`
  - Tạo payment transaction topup
- `POST /wallets/me/withdraw` (optional)
  - Role: `USER`

Pay invoice:

- `POST /invoices/{id}/pay-with-wallet`
  - Role: owner user
  - Transaction:
    - Kiểm tra invoice `UNPAID`
    - Trừ ví + ghi `wallet_transactions (DEBIT)`
    - Cập nhật invoice `PAID`
    - Cập nhật session `PAID`
- `POST /invoices/{id}/pay`
  - Role: owner user
  - Gateway flow (`MOCK`/`VNPAY`/`MOMO`)
  - Tạo `payment_transactions (PENDING)`
- `POST /payments/webhook/{provider}`
  - Public signed webhook
  - Cập nhật `payment_transactions`, `invoice`, `wallet_transactions` nếu cần

Admin:

- `GET /admin/invoices`
- `GET /admin/payments`
- `POST /admin/invoices/{id}/refund` (nếu có yêu cầu)

Tables: `invoices`, `wallets`, `wallet_transactions`, `payment_transactions`.

## 4.6 Notifications

Bảng liên quan: `notifications`, `user_notifications`, `user_devices`.

- `GET /users/me/notifications`
  - Role: `USER`
  - Lấy inbox thông báo của user
- `PUT /users/me/notifications/{id}/read`
  - Role: `USER`
- `PUT /users/me/notifications/read-all`
  - Role: `USER`
- `POST /admin/notifications`
  - Role: `ADMIN`/`OPERATOR`
  - Tạo thông báo broadcast hoặc target user
  - Ghi `notifications` + `user_notifications`
  - Đẩy FCM theo `user_devices`
- `GET /admin/notifications`
  - Role: `ADMIN`/`OPERATOR`

Tables: `notifications`, `user_notifications`, `user_devices`.

## 5) Mapping API -> Layer trong clean architecture

Cần tạo thêm theo pattern đang có:

Domain:

- Entities:
  - `Station`, `Charger`, `ChargingSession`, `ChargingTelemetry`, `ChargerCommand`
  - `Invoice`, `Wallet`, `WalletTransaction`, `PaymentTransaction`
  - `Notification`, `UserNotification`, `UserDevice`, `ChargerHeartbeat`
- Enums:
  - `StationStatus`, `ChargerStatus`, `SessionState`, `InvoiceStatus`
  - `WalletTxType`, `NotifyType`, `CommandType`, `CommandStatus`

Infrastructure/Persistence:

- Thêm `DbSet<>` trong `AppDbContext`
- Thêm `EntityTypeConfiguration` cho từng entity
- Thêm migration cho toàn bộ schema theo dictionary

Application/Interfaces:

- `IStationRepository`, `IChargerRepository`
- `IChargingSessionRepository`, `IChargingTelemetryRepository`, `IChargerCommandRepository`
- `IInvoiceRepository`, `IWalletRepository`, `IWalletTransactionRepository`, `IPaymentTransactionRepository`
- `INotificationRepository`, `IUserNotificationRepository`, `IUserDeviceRepository`, `IChargerHeartbeatRepository`
- Payment abstraction:
  - `IPaymentGateway`
  - `IPaymentWebhookVerifier`

Application/Services:

- `StationService`, `ChargerService`
- `ChargingSessionService`, `TelemetryService`, `CommandService`
- `BillingService`, `WalletService`, `PaymentService`
- `NotificationService`

Api/Controllers:

- `StationsController`, `AdminStationsController`
- `ChargersController`, `AdminChargersController`
- `ChargingSessionsController`, `AdminChargingSessionsController`
- `InvoicesController`, `AdminInvoicesController`
- `WalletController`, `PaymentsController`
- `NotificationsController`, `AdminNotificationsController`

## 6) Thứ tự implementation để kịp tiến độ

Phase 1 - Core charging (ưu tiên cao):

- [x] Stations (public read + admin CRUD, còn thiếu geo filter/charger summary)
- [ ] Chargers read + admin CRUD đầy đủ theo plan (thiếu `GET /stations/{stationId}/chargers`)
- [x] ChargingSessions start/pause/resume/stop
- [ ] Telemetry ingest + command flow đầy đủ (đã có ingest + ack, thiếu `GET /chargers/{chargerCode}/commands/pending`)
- [x] Tạo invoice từ session stop (đã có ở ACK STOP)

### Phase 1 - IoT & Device Hardening (Bổ sung)

- [ ] **MqttBackgroundService**: Hoàn thiện logic xử lý tin nhắn tại Infrastructure.
- [ ] **SignalR Hub integration**: Đẩy dữ liệu từ MQTT Telemetry trực tiếp tới Flutter Client.
- [ ] `GET /api/v1/stations/nearby`: Tìm trạm sạc quanh vị trí GPS (Spatial query).
- [ ] `GET /api/v1/stations/{stationId}/chargers`: Lấy danh sách trụ sạc kèm trạng thái Realtime.
- [ ] `GET /api/v1/admin/chargers/monitoring`: Dashboard giám sát trạng thái kết nối (Last Seen) của toàn bộ trụ sạc.

Phase 2 - Payment/Wallet:

- Wallet read/topup
- Pay invoice with wallet
- Payment transaction + webhook mock

### Phase 2 - Payment & Wallet (Bổ sung chi tiết)

- [ ] `GET /api/v1/wallets/me`: Xem số dư ví và lịch sử giao dịch (`wallet_transactions`).
- [ ] `POST /api/v1/wallets/topup`: Tích hợp VNPAY Sandbox để nạp tiền vào ví.
- [ ] `POST /api/v1/invoices/{id}/pay`: Logic trừ tiền ví nội bộ (Debit transaction) và cập nhật trạng thái hóa đơn thành `PAID`.
- [ ] **Automated Billing**: Logic tự động chuyển Session sang `BILLED` và tạo `Invoice` ngay khi nhận được ACK STOP từ MQTT.

Phase 3 - Notification + Device:

- User device registration (FCM token)
- Notification broadcast/target
- User inbox read/read-all

Phase 4 - Hardening:

- Authorization matrix đầy đủ
- Idempotency cho payment/topup
- Audit log + observability + rate limit
- Integration tests e2e các flow chính

## 7) Definition of Done (DoD)

Mỗi endpoint được coi là xong khi đạt đủ các tiêu chí:

- Có DTO request/response + validation rõ ràng
- Có unit test service layer
- Có integration test controller cho happy path + error path
- Có migration/schema map đúng với DB dictionary
- Có phân quyền role/owner đúng
- Có log + tracing cho thao tác quan trọng (session/payment/command)

## 8) Checklist tracking nhanh

- [x] Auth APIs
- [x] User profile APIs cơ bản
- [x] Admin users APIs cơ bản
- [x] Stations APIs
- [x] Chargers APIs
- [x] Charging sessions APIs
- [ ] Telemetry + commands APIs (partial: đã có telemetry ingest + ack, thiếu pending command pull + admin monitoring endpoints)
- [ ] Invoice APIs
- [ ] Wallet APIs
- [ ] Payment APIs
- [ ] Notification APIs
- [ ] Heartbeat APIs

## 9) Hardware Simulator (ESP32 - PlatformIO)

Hệ thống sử dụng thiết bị giả lập dựa trên vi điều khiển ESP32 để mô phỏng thực tế:

- **Ngôn ngữ**: C++ (Arduino Framework).
- **Thư viện**: `PubSubClient` (MQTT), `ArduinoJson`, `time.h` (NTP Sync).
- **Cơ chế**:
  - Sử dụng **NTP Server** để đồng bộ giờ quốc tế (UTC), gửi kèm bản tin dưới định dạng ISO8601.
  - **Telemetry Loop**: Tự động tính toán công suất (W) và điện năng tích lũy (Wh) dựa trên công thức vật lý để gửi về Backend mỗi 3 giây.
  - **Command Handler**: Lắng nghe và phản hồi tức thời (ACK) các lệnh từ Server theo trạng thái `SUCCESS`/`FAILED`.
