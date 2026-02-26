# Smart Charging Backend - API Implementation Plan

Tài liệu này là backlog kỹ thuật để hoàn thành các API theo `smart_charging_database_dictionary.xlsx`, phù hợp kiến trúc:

- `Backend.Domain`
- `Backend.Application`
- `Backend.Infrastructure`
- `Backend.Api`

Ngày cập nhật: 2026-02-25.

## 1) Hiện trạng backend

Đã có sẵn:

- `api/v1/auth/*` (register, request-otp, verify-otp, login, change-password, forgot-password)
- `api/v1/users/me` (get/update profile, verify email/phone change)
- `api/v1/admin/users/*` (list/get/update status/get roles/update roles)

Mới đang cover một phần nhỏ schema (`users`, `user_roles`, `otp_requests`). Các bảng còn lại cần bổ sung API.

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

- `GET /stations`
  - Public/User
  - Filter: `search`, `status`, `lat`, `lng`, `radiusKm`
- `GET /stations/{id}`
  - Public/User
  - Trả về thông tin trạm + summary số charger
- `POST /admin/stations`
  - Role: `ADMIN`/`OPERATOR`
- `PUT /admin/stations/{id}`
  - Role: `ADMIN`/`OPERATOR`
- `PUT /admin/stations/{id}/status`
  - Role: `ADMIN`/`OPERATOR`
- `DELETE /admin/stations/{id}`
  - Role: `ADMIN` (soft delete bằng status)

Tables: `stations`.

## 4.3 Chargers + Heartbeat

Bảng liên quan: `chargers`, `charger_heartbeats`.

- `GET /stations/{stationId}/chargers`
  - Public/User
  - Danh sách charger theo trạm
- `GET /chargers/{id}`
  - Public/User
  - Chi tiết charger, trạng thái, giá/kWh
- `POST /admin/chargers`
  - Role: `ADMIN`/`OPERATOR`
- `PUT /admin/chargers/{id}`
  - Role: `ADMIN`/`OPERATOR`
- `PUT /admin/chargers/{id}/status`
  - Role: `ADMIN`/`OPERATOR`
- `POST /chargers/{chargerCode}/heartbeat`
  - Device (API key/JWT thiết bị)
  - Ghi `charger_heartbeats`, cập nhật `chargers.last_seen_at`
- `GET /admin/chargers/{id}/heartbeats`
  - Role: `ADMIN`/`OPERATOR`
  - Monitor online/offline

Tables: `chargers`, `charger_heartbeats`.

## 4.4 Charging Sessions + Telemetry + Commands

Bảng liên quan: `charging_sessions`, `charging_telemetry`, `charger_commands`.

User flow:

- `POST /charging-sessions`
  - Role: `USER`
  - Tạo session (`chargerId`, optional `targetAmount`)
  - Validate charger available
- `GET /charging-sessions/{id}`
  - Role: owner user / `ADMIN` / `OPERATOR`
- `GET /users/me/charging-sessions`
  - Role: `USER`
  - Lịch sử session của user
- `POST /charging-sessions/{id}/start`
  - Role: owner user
  - Tạo command `START`
- `POST /charging-sessions/{id}/pause`
  - Role: owner user
  - Tạo command `PAUSE`
- `POST /charging-sessions/{id}/resume`
  - Role: owner user
  - Tạo command `RESUME`
- `POST /charging-sessions/{id}/stop`
  - Role: owner user
  - Tạo command `STOP`

Device/integration flow:

- `POST /chargers/{chargerCode}/telemetry`
  - Device
  - Lưu telemetry, tính `energy_kwh`, `cost`, cập nhật `charging_sessions.updated_at`
- `POST /chargers/{chargerCode}/commands/{commandId}/ack`
  - Device
  - Cập nhật status command: `ACKED`/`FAILED` + payload
- `GET /chargers/{chargerCode}/commands/pending`
  - Device
  - Pull command cho charger (nếu không dùng MQTT push)

Admin monitoring:

- `GET /admin/charging-sessions`
  - Role: `ADMIN`/`OPERATOR`
  - Filter theo `state`, `chargerId`, `userId`, `from`, `to`
- `GET /admin/charging-sessions/{id}/telemetry`
  - Role: `ADMIN`/`OPERATOR`
- `GET /admin/charging-sessions/{id}/commands`
  - Role: `ADMIN`/`OPERATOR`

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

- Stations, Chargers (read + admin CRUD)
- ChargingSessions start/pause/resume/stop
- Telemetry ingest + command ack
- Tạo invoice từ session stop

Phase 2 - Payment/Wallet:

- Wallet read/topup
- Pay invoice with wallet
- Payment transaction + webhook mock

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
- [ ] Stations APIs
- [ ] Chargers APIs
- [ ] Charging sessions APIs
- [ ] Telemetry + commands APIs
- [ ] Invoice APIs
- [ ] Wallet APIs
- [ ] Payment APIs
- [ ] Notification APIs
- [ ] Heartbeat APIs
