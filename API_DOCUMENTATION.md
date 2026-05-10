# Tài liệu API

## Tổng quan
- Base URL: `/api/v1`
- Phần lớn các endpoint trả về wrapper chung:
  - `ApiResponse.Ok(data, message?)`
  - `ApiResponse.Fail(message, errorCode?)`
- Các endpoint có `Authorize` yêu cầu token JWT.
- Một số endpoint yêu cầu role cụ thể: `ADMIN`, `OPERATOR`, `USER`.

## Cấu trúc response chung
### Success
```json
{
  "success": true,
  "data": ...,          
  "message": "...",
  "errorCode": null
}
```

### Fail
```json
{
  "success": false,
  "data": null,
  "message": "...",
  "errorCode": "..."
}
```

> Lưu ý: Một số endpoint trả về object riêng không đóng gói `ApiResponse` (ví dụ `vnpay-ipn`, `Auth/Login`).

---

## 1. Auth

### POST `/api/v1/auth/register`
- Auth: không
- Request body:
```json
{
  "phone": "string?",
  "email": "string?",
  "fullName": "string",
  "password": "string"
}
```
- Response:
  - `success: true` nếu đăng ký thành công.
  - Thông báo: "Đăng ký thành công. Vui lòng xác thực OTP."

### POST `/api/v1/auth/request-otp`
- Auth: không
- Request body:
```json
{
  "phoneOrEmail": "string",
  "purpose": "string"
}
```
- Response:
  - `success: true`
  - Thông báo: "OTP đã được gửi."

### POST `/api/v1/auth/verify-otp`
- Auth: không
- Request body:
```json
{
  "phoneOrEmail": "string",
  "purpose": "string",
  "code": "string"
}
```
- Response:
  - `success: true`
  - Thông báo: "Xác thực OTP thành công."

### POST `/api/v1/auth/login`
- Auth: không
- Request body:
```json
{
  "phoneOrEmail": "string",
  "password": "string"
}
```
- Response:
```json
{
  "success": true | false,
  "data": {
    "accessToken": "string",
    "expiresAt": "datetime",
    "userId": "guid",
    "roles": ["string"]
  },
  "message": "string",
  "errorCode": "string?"
}
```

### POST `/api/v1/auth/change-password`
- Auth: có
- Request body:
```json
{
  "currentPassword": "string",
  "newPassword": "string"
}
```
- Response: `success: true` với message "Đổi mật khẩu thành công."

### POST `/api/v1/auth/forgot-password/request-otp`
- Auth: không
- Request body:
```json
{
  "phoneOrEmail": "string"
}
```
- Response: `success: true`, message "OTP đặt lại mật khẩu đã được gửi."

### POST `/api/v1/auth/forgot-password/confirm`
- Auth: không
- Request body:
```json
{
  "phoneOrEmail": "string",
  "code": "string",
  "newPassword": "string"
}
```
- Response: `success: true`, message "Đặt lại mật khẩu thành công."

---

## 2. User

### GET `/api/v1/users/me`
- Auth: có
- Query: none
- Response data: `UserMeResponse`
```json
{
  "id": "guid",
  "phone": "string?",
  "email": "string?",
  "fullName": "string?",
  "isVerified": true,
  "isActive": true,
  "roles": ["string"],
  "vehicleModelId": "guid?",
  "vehicleModelName": "string?"
}
```

### PUT `/api/v1/users/me`
- Auth: có
- Request body:
```json
{
  "fullName": "string?",
  "email": "string?",
  "phone": "string?"
}
```
- Response: `success: true`, message "Đã gửi yêu cầu cập nhật. Vui lòng xác thực OTP để hoàn tất."

### GET `/api/v1/users/me/charging-sessions`
- Auth: có
- Query params:
  - `state` = `SessionState?`
  - `from` = `DateTime?`
  - `to` = `DateTime?`
  - `page` = int (default 1)
  - `pageSize` = int (default 20)
- Response data: `PagedResult<SessionListItem>`
  - `SessionListItem` có: `id`, `chargerId`, `state`, `startAt`, `endAt`, `energyKwh`, `cost`, `createdAt`, `updatedAt`

### POST `/api/v1/users/me/verify-email-change`
- Auth: có
- Request body:
```json
{
  "code": "string"
}
```
- Response: `success: true`, message "Đổi email thành công."

### POST `/api/v1/users/me/verify-phone-change`
- Auth: có
- Request body:
```json
{
  "code": "string"
}
```
- Response: `success: true`, message "Đổi số điện thoại thành công."

### POST `/api/v1/users/me/devices`
- Auth: có
- Request body:
```json
{
  "fcmToken": "string",
  "deviceName": "string?",
  "deviceOs": "string?"
}
```
- Response: `success: true`, message "Device bound successfully."

### DELETE `/api/v1/users/me/devices/{fcmToken}`
- Auth: có
- Response: `success: true`, message "Device unbound successfully."

---

## 3. Wallet

### GET `/api/v1/wallets/me`
- Auth: có
- Response data: `WalletResponse`
```json
{
  "id": "guid",
  "userId": "guid",
  "balance": 0.0,
  "createdAt": "datetime",
  "updatedAt": "datetime?"
}
```

### GET `/api/v1/wallets/me/transactions`
- Auth: có
- Query params:
  - `page` = int (default 1)
  - `pageSize` = int (default 20)
- Response data: `PagedResult<RichTransactionResponse>`
  - Bao gồm `amount`, `txType`, `description`, `createdAt`, `sessionId`, `invoiceId`, `stationName`, `chargerName`, `energyKwh`, `paymentStatus`, ...

### POST `/api/v1/wallets/me/topup`
- Auth: có
- Request body:
```json
{
  "amount": decimal,
  "description": "string?"
}
```
- Response data: nội dung phụ thuộc service, kèm message "Nạp tiền thành công".

### POST `/api/v1/wallets/me/topup/vnpay`
- Auth: có
- Request body giống `/topup`
- Response data: nội dung trả về từ VNPay topup khởi tạo.

---

## 4. Invoice

### GET `/api/v1/invoices`
- Auth: có
- Query params:
  - `status` = `InvoiceStatus?`
  - `from` = `DateTimeOffset?`
  - `to` = `DateTimeOffset?`
  - `page` = int (default 1)
  - `pageSize` = int (default 20)
- Response data: `PagedResult<InvoiceDto?>` (tùy implementation, gồm thông tin invoice, status, amount, ...)

### GET `/api/v1/invoices/{id}`
- Auth: có
- Response data: chi tiết invoice nếu là owner.
- Nếu invoice không tồn tại: `404` với errorCode `NOT_FOUND`.
- Nếu không phải owner: `403` with errorCode `FORBIDDEN`.

### POST `/api/v1/invoices/{id}/pay`
- Auth: có
- Response: `success: true`, payload trả về kết quả thanh toán nếu thành công.
- Lỗi có thể trả `400` hoặc `403`.

### POST `/api/v1/invoices/{id}/pay-vnpay`
- Auth: có
- Response: `success: true`, payload khởi tạo VNPay.
- Lỗi trả `400` hoặc `403`.

---

## 5. Payment / VNPay

### GET `/api/v1/payments/vnpay-ipn`
- Auth: không
- Query params: tất cả param VNPay gửi qua query string.
- Response:
```json
{
  "RspCode": "string",
  "Message": "string"
}
```

### GET `/api/v1/payments/vnpay-return`
- Auth: không
- Response: `success: true`, message "Giao dịch hoàn tất. Vui lòng quay lại ứng dụng."

---

## 6. Booking

### POST `/api/v1/bookings`
- Auth: có
- Request body:
```json
{
  "chargerId": "guid",
  "userLat": double,
  "userLng": double
}
```
- Response data: `BookingResponse`
  - `id`, `bookingCode`, `chargerId`, `chargerCode`, `status`, `startTime`, `expiryTime`, `bookingFee`, `distanceKm`, `createdAt`
- Lỗi: `400` với errorCode `BOOKING_ERROR` hoặc `403`.

### GET `/api/v1/bookings/me/active`
- Auth: có
- Response data: `BookingResponse` hoặc `null` nếu không có booking đang chờ.

### DELETE `/api/v1/bookings/{bookingId}`
- Auth: có
- Response: `success: true`, message hủy booking.
- Lỗi: `400` hoặc `403`.

### POST `/api/v1/bookings/scan-qr`
- Auth: có
- Request body:
```json
{
  "chargerId": "string", 
  "userLat": double,
  "userLng": double,
  "qrCodeData": "string"
}
```
- Response data: `QrScanResponse`
  - `status`: `SUCCESS` hoặc `ERROR`
  - `message`: `string`
  - `data`: nếu `SUCCESS`, gồm `isReserved`, `bookingId`, `config`
    - `config`: `pricePerKwh`, `maxPower`, `suggestedTarget`

---

## 7. Charging Sessions

### GET `/api/v1/charging-sessions`
- Auth: có
- Roles: `ADMIN`, `OPERATOR`
- Query params:
  - `userId` = guid?
  - `chargerId` = guid?
  - `state` = `SessionState?`
  - `from` = `DateTime?`
  - `to` = `DateTime?`
  - `page` = int (default 1)
  - `pageSize` = int (default 20)
- Response data: `PagedResult<SessionListItem>`

### POST `/api/v1/charging-sessions`
- Auth: có
- Roles: `ADMIN`, `OPERATOR`, `USER`
- Request body:
```json
{
  "chargerId": "guid",
  "targetAmount": decimal?
}
```
- Response data: `SessionDetailResponse`
  - `id`, `userId`, `chargerId`, `state`, `startAt`, `endAt`, `energyKwh`, `cost`, `targetAmount`, `currency`, `createdAt`, `updatedAt`, `invoiceId`

### GET `/api/v1/charging-sessions/{id}`
- Auth: có
- Roles: `ADMIN`, `OPERATOR`, `USER`
- Response data: `SessionDetailResponse`

### POST `/api/v1/charging-sessions/{id}/start`
- Auth: có
- Roles: `ADMIN`, `OPERATOR`, `USER`
- Response data: `CommandResponse`

### POST `/api/v1/charging-sessions/{id}/pause`
- Auth: có
- Roles: `ADMIN`, `OPERATOR`, `USER`
- Response data: `CommandResponse`

### POST `/api/v1/charging-sessions/{id}/resume`
- Auth: có
- Roles: `ADMIN`, `OPERATOR`, `USER`
- Response data: `CommandResponse`

### POST `/api/v1/charging-sessions/{id}/stop`
- Auth: có
- Roles: `ADMIN`, `OPERATOR`, `USER`
- Response data: `CommandResponse`

---

## 8. Notifications

### GET `/api/v1/notifications`
- Auth: có
- Query params:
  - `isRead` = bool?
  - `page` = int (default 1)
  - `pageSize` = int (default 20)
- Response data: list hoặc trang của thông báo người dùng.

### GET `/api/v1/notifications/unread-count`
- Auth: có
- Response data:
```json
{ "unreadCount": int }
```

### PUT `/api/v1/notifications/{id}/read`
- Auth: có
- Response: `success: true`, message "Đã đánh dấu là đã đọc."

### PUT `/api/v1/notifications/read-all`
- Auth: có
- Response: `success: true`, message "Đã đánh dấu tất cả là đã đọc."

---

## 9. Stations

### GET `/api/v1/stations`
- Auth: không
- Query params:
  - `search` = string?
  - `status` = `StationStatus?`
  - `onlyAvailable` = bool (default false)
  - `page` = int (default 1)
  - `pageSize` = int (default 20)
- Response data: `PagedResult<StationListItem>`

### GET `/api/v1/stations/nearby`
- Auth: không
- Query params:
  - `lat` = double (required)
  - `lng` = double (required)
  - `radiusKm` = double (default 10)
  - `page` = int (default 1)
  - `pageSize` = int (default 20)
  - `onlyAvailable` = bool (default false)
- Response data: `PagedResult<NearbyStationItem>`

### GET `/api/v1/stations/{id}`
- Auth: không
- Response data: `StationDetailResponse`

---

## 10. Chargers

### GET `/api/v1/chargers/{id}`
- Auth: không
- Response data: `ChargerDetailResponse`

### GET `/api/v1/chargers/stations/{stationId}`
- Auth: không
- Query params:
  - `status` = `ChargerStatus?`
  - `page` = int (default 1)
  - `pageSize` = int (default 20)
- Response data: `PagedResult<ChargerListItem>`

---

## 11. Thiết bị charger / Device

### POST `/api/v1/chargers/{chargerCode}/telemetry`
- Auth: không
- Request body:
```json
{
  "sessionId": "guid",
  "ts": "datetime",
  "energyWhTotal": decimal,
  "voltage": decimal?,
  "current": decimal?,
  "powerW": decimal?,
  "temperatureC": decimal?,
  "payloadJson": "string?"
}
```
- Response: `success: true`, message "OK"

### POST `/api/v1/chargers/{chargerCode}/commands/{commandId}/ack`
- Auth: không
- Request body:
```json
{
  "success": boolean,
  "responsePayload": "string?",
  "errorMessage": "string?"
}
```
- Response: `success: true`, message "OK"

---

## 12. Vehicles & Journey Calculation

### GET `/api/v1/vehicles`
- Auth: không
- Query params:
  - `brand` = string?
- Response data: list `VehicleModelResponse`
  - `id`, `brand`, `modelName`, `batteryCapacityKwh`, `energyConsumptionKwhPerKm`, `imageUrl`

### GET `/api/v1/vehicles/{id}`
- Auth: không
- Response data: `VehicleModelResponse`

### POST `/api/v1/vehicles/{vehicleId}/journey-calc`
- Auth: không
- Request body:
```json
{
  "distanceKm": double,
  "currentBatteryPct": double,
  "pricePerKwh": decimal,
  "safetyBufferPct": double
}
```
- Response data: `JourneyCalcResponse`
  - Thông tin xe, requiredEnergyKwh, estimatedChargeCost, isEnoughToContinue, message, v.v.

### PATCH `/api/v1/users/me/vehicle`
- Auth: có
- Request body:
```json
{
  "vehicleModelId": "guid?"
}
```
- Response: `success: true`, message từ service.

### POST `/api/v1/chargers/{chargerId}/journey-calc`
- Auth: có
- Request body:
```json
{
  "distanceKm": double,
  "currentBatteryPct": double,
  "safetyBufferPct": double
}
```
- Response data: `JourneyCalcResponse`

### POST `/api/v1/journey-calc`
- Auth: có
- Request body:
```json
{
  "distanceKm": double,
  "currentBatteryPct": double,
  "waypoints": [ { "lat": double, "lng": double } ],
  "safetyBufferPct": double
}
```
- Response data: `JourneyCalcResponse`
  - Có thể bao gồm `suggestedStation` nếu tính trên tuyến đường.

---

## 13. Admin

### Admin Stations
#### GET `/api/v1/admin/stations`
- Auth: có, roles = `ADMIN`, `OPERATOR`
- Query params: `search`, `status`, `onlyAvailable`, `page`, `pageSize`
- Response data: `PagedResult<StationListItem>`

#### GET `/api/v1/admin/stations/{id}`
- Auth: có, roles = `ADMIN`, `OPERATOR`
- Response data: `StationDetailResponse`

#### POST `/api/v1/admin/stations`
- Auth: có, roles = `ADMIN`, `OPERATOR`
- Request body:
```json
{
  "name": "string",
  "address": "string",
  "lat": decimal?,
  "lng": decimal?
}
```

#### PUT `/api/v1/admin/stations/{id}`
- Auth: có, roles = `ADMIN`, `OPERATOR`
- Request body:
```json
{
  "name": "string?",
  "address": "string?",
  "lat": decimal?,
  "lng": decimal?
}
```

#### PUT `/api/v1/admin/stations/{id}/status`
- Auth: có, roles = `ADMIN`, `OPERATOR`
- Request body:
```json
{
  "status": "StationStatus"
}
```

#### DELETE `/api/v1/admin/stations/{id}`
- Auth: có, roles = `ADMIN`, `OPERATOR`
- Response: `success: true`

---

### Admin Chargers
#### GET `/api/v1/admin/chargers`
- Auth: có, role = `ADMIN`
- Query params: `search`, `status`, `page`, `pageSize`
- Response data: `PagedResult<ChargerListItem>`

#### GET `/api/v1/admin/chargers/monitoring`
- Auth: có, role = `ADMIN`
- Response data: list `ChargerMonitoringItem`

#### GET `/api/v1/admin/chargers/{id}`
- Auth: có, role = `ADMIN`
- Response data: `ChargerDetailResponse`

#### POST `/api/v1/admin/chargers`
- Auth: có, role = `ADMIN`
- Request body:
```json
{
  "stationId": "guid",
  "chargerCode": "string",
  "displayName": "string?",
  "maxPowerW": int,
  "pricePerKwh": decimal
}
```

#### PUT `/api/v1/admin/chargers/{id}`
- Auth: có, role = `ADMIN`
- Request body:
```json
{
  "stationId": "guid?",
  "chargerCode": "string?",
  "displayName": "string?",
  "maxPowerW": int?,
  "pricePerKwh": decimal?
}
```

#### PUT `/api/v1/admin/chargers/{id}/status`
- Auth: có, role = `ADMIN`
- Request body:
```json
{
  "status": "ChargerStatus"
}
```

#### DELETE `/api/v1/admin/chargers/{id}`
- Auth: có, role = `ADMIN`
- Response: `success: true`

#### GET `/api/v1/admin/chargers/{id}/heartbeats`
- Auth: có, role = `ADMIN`
- Query params: `from`, `to`, `page`, `pageSize`
- Response data:
```json
{
  "items": [
    { "id": number, "ts": "datetime", "firmwareVersion": "string?", "ipAddress": "string?" }
  ],
  "total": number,
  "page": int,
  "pageSize": int
}
```

---

### Admin Users
#### GET `/api/v1/admin/users`
- Auth: có, role = `ADMIN`
- Query params: `search`, `isActive`, `isVerified`, `page`, `pageSize`
- Response data: danh sách người dùng.

#### GET `/api/v1/admin/users/{id}`
- Auth: có, role = `ADMIN`
- Response data: user detail.

#### PUT `/api/v1/admin/users/{id}/status`
- Auth: có, role = `ADMIN`
- Request body:
```json
{
  "isActive": bool
}
```

#### GET `/api/v1/admin/users/{id}/roles`
- Auth: có, role = `ADMIN`
- Response data: danh sách role của user.

#### PUT `/api/v1/admin/users/{id}/roles`
- Auth: có, role = `ADMIN`
- Request body:
```json
{
  "roles": ["string"]
}
```

---

### Admin Invoices
#### GET `/api/v1/admin/invoices`
- Auth: có, roles = `ADMIN`, `OPERATOR`
- Query params: `userId`, `status`, `from`, `to`, `page`, `pageSize`
- Response data: `PagedResult<InvoiceDto>`

#### GET `/api/v1/admin/invoices/{id}`
- Auth: có, roles = `ADMIN`, `OPERATOR`
- Response data: chi tiết invoice.

---

### Admin Notifications
#### POST `/api/v1/admin/notifications`
- Auth: có, role = `ADMIN`
- Request body:
```json
{
  "title": "string",
  "body": "string",
  "type": "SYSTEM|...",
  "data": "string?",
  "userId": "guid?"
}
```
- Nếu `userId` để trống: gửi broadcast cho toàn bộ user.
- Nếu có `userId`: gửi cho user cụ thể.

---

## Ghi chú quan trọng
- Các endpoint `Admin` và `ChargingSessions` có yêu cầu role chi tiết.
- `Vehicle` endpoint `/api/v1/users/me/vehicle` dùng route tuyệt đối và cần JWT.
- Endpoint `payments/vnpay-ipn` nhận query string VNPay trực tiếp.
- Một vài endpoint trả về dữ liệu khác với wrapper chung; cần kiểm tra nhà triển khai frontend nếu cần.
