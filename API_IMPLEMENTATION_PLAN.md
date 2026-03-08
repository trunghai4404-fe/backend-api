# Smart Charging Backend - Kế hoạch Triển khai API

Tài liệu này cập nhật lại theo code thực tế trong repository.

Ngày cập nhật: 2026-03-03.

## 1) Tổng quan tiến độ hiện tại

- Trạng thái tổng thể: đang ở mức **MVP Core Charging**, chưa sang giai đoạn thanh toán/đầy đủ.
- Đã hoàn thành tốt:
  - Auth cơ bản (register/login/otp/change-password/forgot-password).
  - User profile cơ bản.
  - Admin users cơ bản.
  - Stations CRUD (public + admin).
  - Chargers CRUD (public detail + admin CRUD).
  - Charging session flow cơ bản (create/start/pause/resume/stop/target-amount).
  - Telemetry ingest, command ACK, tự động tạo hóa đơn (invoice) khi ACK STOP thành công hoặc đạt target amount.
  - MQTT worker + dispatcher + handlers.
  - SignalR realtime push telemetry (group theo session).
- Chưa hoàn thành:
  - Wallet/Payment/Notifications/UserDevices.
  - Invoice APIs cho user/admin.
  - Heartbeat APIs và bảng `charger_heartbeats`.
  - Endpoint lấy pending commands cho device.
  - Hardening authorization/secure device endpoints.

## 2) Ma trận API theo module (theo code hiện tại)

### 2.1 Auth + User + AdminUser

Đã có:

- `POST /api/v1/auth/register`
- `POST /api/v1/auth/request-otp`
- `POST /api/v1/auth/verify-otp`
- `POST /api/v1/auth/login`
- `POST /api/v1/auth/change-password` (Authorize)
- `POST /api/v1/auth/forgot-password/request-otp`
- `POST /api/v1/auth/forgot-password/confirm`
- `GET /api/v1/users/me` (Authorize)
- `PUT /api/v1/users/me` (Authorize)
- `POST /api/v1/users/me/verify-email-change` (Authorize)
- `POST /api/v1/users/me/verify-phone-change` (Authorize)
- `GET /api/v1/admin/users` (ADMIN)
- `GET /api/v1/admin/users/{id}` (ADMIN)
- `PUT /api/v1/admin/users/{id}/status` (ADMIN)
- `GET /api/v1/admin/users/{id}/roles` (ADMIN)
- `PUT /api/v1/admin/users/{id}/roles` (ADMIN)

Còn thiếu:

- User devices (`/users/me/devices*`) chưa có.

Lưu ý kỹ thuật:

- Luồng verify email change đang có nguy cơ sai purpose OTP (`VERIFY_INFO_CHANGE` vs `VERIFY_EMAIL_CHANGE`), cần fix để flow email-change ổn định.

### 2.2 Stations

Đã có:

- `GET /api/v1/stations`
- `GET /api/v1/stations/{id}`
- `GET /api/v1/stations/{stationId}/chargers` (Đã map controller)
- `GET /api/v1/admin/stations`
- `GET /api/v1/admin/stations/{id}`
- `POST /api/v1/admin/stations`
- `PUT /api/v1/admin/stations/{id}`
- `PUT /api/v1/admin/stations/{id}/status`
- `DELETE /api/v1/admin/stations/{id}`

Còn thiếu:

- `GET /api/v1/stations/nearby` (geo/spatial query).
- Geo filter (`lat,lng,radiusKm`) trong `GET /stations`.

### 2.3 Chargers + Heartbeat

Đã có:

- `GET /api/v1/chargers/{id}`
- `GET /api/v1/admin/chargers`
- `GET /api/v1/admin/chargers/{id}`
- `POST /api/v1/admin/chargers`
- `PUT /api/v1/admin/chargers/{id}`
- `PUT /api/v1/admin/chargers/{id}/status`
- `DELETE /api/v1/admin/chargers/{id}`

Còn thiếu:

- `POST /api/v1/chargers/{chargerCode}/heartbeat` (HTTP).
- `GET /api/v1/admin/chargers/{id}/heartbeats`.
- `GET /api/v1/admin/chargers/monitoring`.

Đã có một phần qua MQTT:

- Topic `chargers/{code}/heartbeat` được subscribe.
- Handler cập nhật `chargers.last_seen_at`.
- Chưa có bảng `charger_heartbeats` để lưu lịch sử heartbeat.

### 2.4 Charging Sessions + Telemetry + Commands

Đã có:

- `GET /api/v1/charging-sessions`
- `POST /api/v1/charging-sessions`
- `GET /api/v1/charging-sessions/{id}`
- `POST /api/v1/charging-sessions/{id}/start`
- `POST /api/v1/charging-sessions/{id}/pause`
- `POST /api/v1/charging-sessions/{id}/resume`
- `POST /api/v1/charging-sessions/{id}/stop`
- `POST /api/v1/chargers/{chargerCode}/telemetry`
- `POST /api/v1/chargers/{chargerCode}/commands/{commandId}/ack`

Còn thiếu:

- `GET /api/v1/chargers/{chargerCode}/commands/pending` (repository đã có hàm lấy pending).
- `GET /api/v1/users/me/charging-sessions` (alias/owner-scope rõ ràng).
- `GET /api/v1/admin/charging-sessions`
- `GET /api/v1/admin/charging-sessions/{id}/telemetry`
- `GET /api/v1/admin/charging-sessions/{id}/commands`

Hardening cần làm ngay:

- Charging sessions controller chưa đặt `[Authorize]`.
- Matrix owner/admin/operator chưa được siết (đặc biệt list/get/start/pause/resume/stop).
- Device endpoints (`telemetry`, `ack`) chưa có auth/signature riêng cho charger.

### 2.5 Billing + Wallet + Payment

Đã có:

- Entity/repository `invoices`.
- Auto tạo invoice khi command `STOP` được ACK thành công hoặc đạt target lượng sạc.

Còn thiếu:

- Toàn bộ API invoice cho user/admin.
- Toàn bộ API wallet/payment.
- Payment webhook flow.
- Các API thao tác chuyên sâu với `InvoiceService`.

### 2.6 Notifications + User Devices

Trạng thái:

- Chưa implement domain, repository, service, controller.
- Chưa có `user_devices`, `notifications`, `user_notifications`.

## 3) Tiến độ schema/domain theo database dictionary

### 3.1 Enums

Đã có:

- `user_role`
- `station_status`
- `charger_status`
- `session_state`
- `invoice_status`
- `command_type`
- `command_status`

Còn thiếu:

- `wallet_tx_type`
- `notify_type`

### 3.2 Business tables

Đã có:

- `users`
- `user_roles`
- `otp_requests`
- `stations`
- `chargers`
- `charging_sessions`
- `charging_telemetry`
- `charger_commands`
- `invoices`

Còn thiếu:

- `wallets`
- `wallet_transactions`
- `payment_transactions`
- `notifications`
- `user_notifications`
- `user_devices`
- `charger_heartbeats`

## 4) Ưu tiên implementation cập nhật

### P0 - Bắt buộc trước khi mở rộng API mới

- [x] Thêm `[Authorize]` cho `ChargingSessionsController`.
- [x] Bổ sung owner-check cho session endpoints; tách quyền admin/operator rõ ràng.
- [x] Bảo mật device endpoints (`telemetry`, `ack`) bằng Device Secret thông qua cơ chế xác thực Username/Password của MQTT Broker.
- [x] Sửa flow OTP verify email change để đồng bộ purpose.

### P1 - Hoàn tất Core Charging Phase 1

- [x] `GET /api/v1/stations/{stationId}/chargers` (dùng lại `ChargerService.ListByStationAsync`).
- [ ] `GET /api/v1/chargers/{chargerCode}/commands/pending`. (Không cần thiết)
- [x] Heartbeat persistence: tạo `charger_heartbeats` + endpoint admin xem history.
- [x] `GET /api/v1/admin/chargers/monitoring`.
- [x] `GET /api/v1/stations/nearby`.

### P2 - Billing/Wallet/Payment

- [ ] Xây dựng các Controller cho Invoice `InvoicesController`.
- [ ] Wallet domain + repositories + APIs (`/wallets/me`, transactions, topup).
- [ ] Payment transactions + webhook (mock trước, provider thật sau).
- [ ] Thanh toán hóa đơn bằng ví và flow đổi trạng thái session/invoice.

### P3 - Notifications + Device

- [ ] `user_devices` APIs (`GET/POST/DELETE/deactivate`).
- [ ] Notification inbox user (`list`, `read`, `read-all`).
- [ ] Admin notification broadcast/target user + push FCM.

### P4 - Hardening + Quality

- [ ] Idempotency key cho topup/pay.
- [ ] Audit log cho command/session/payment.
- [ ] Rate limit cho auth/device endpoints.
- [ ] Integration tests cho core flow: create session -> start -> telemetry -> stop -> ack -> invoice.

## 5) Definition of Done (DoD)

Mỗi endpoint chỉ được đánh dấu "xong" khi đạt đủ:

- [ ] DTO request/response + validation.
- [ ] Authorization đúng matrix role/owner.
- [ ] Unit tests service layer.
- [ ] Integration tests controller (happy path + error path).
- [ ] Migration/schema map đúng với database dictionary.
- [ ] Logging/trace cho thao tác quan trọng.

## 6) Checklist tracking nhanh

- [x] Auth APIs
- [x] User profile APIs cơ bản
- [x] Admin users APIs
- [x] Stations APIs cơ bản
- [x] Chargers APIs cơ bản
- [x] Charging sessions flow cơ bản (kèm target amount)
- [x] Telemetry ingest + command ack + auto invoice (MQTT path)
- [x] MQTT worker + dispatcher + handlers
- [x] SignalR realtime telemetry
- [x] Station chargers endpoint
- [x] Pending commands endpoint
- [x] Heartbeat APIs + heartbeat history table
- [ ] Invoice APIs đầy đủ
- [ ] Wallet APIs
- [ ] Payment APIs
- [ ] Notification + user devices APIs
- [ ] Test coverage cho core flow
