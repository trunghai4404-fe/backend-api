# Dynamic Pricing Integration Guide

Tài liệu này mô tả luồng Dynamic Pricing đã hoàn thành để frontend CMS và mobile tích hợp.

Base API hiện tại: `/api/v1`

Tất cả response API dùng wrapper chung:

```json
{
  "success": true,
  "message": "optional",
  "data": {}
}
```

Khi lỗi:

```json
{
  "success": false,
  "message": "Error message",
  "errorCode": "ERROR_CODE"
}
```

Enum được serialize dạng string.

## 1. Tổng Quan Nghiệp Vụ

Dynamic Pricing tính giá sạc hiện tại theo công thức:

```text
final_price_per_kwh =
  base_price_per_kwh
  * time_multiplier
  * occupancy_multiplier
  * holiday_multiplier
```

Sau đó áp dụng `min_price_per_kwh` / `max_price_per_kwh` nếu có, rồi làm tròn về bội số 100 VND.

Giá gốc lấy từ:

```text
chargers.price_per_kwh
```

Khi bắt đầu phiên sạc, backend chốt giá vào:

```text
charging_sessions.applied_price_per_kwh
charging_sessions.pricing_snapshot_json
```

Khi tính tiền phiên sạc và tạo invoice, backend dùng:

```text
charging_sessions.applied_price_per_kwh
```

không dùng trực tiếp `chargers.price_per_kwh` nữa nếu session đã có giá chốt.

## 2. Luồng Mobile

### 2.1. User xem giá hiện tại của một trụ

Mobile gọi:

```http
GET /api/v1/me/chargers/{chargerId}/current-price
Authorization: Bearer <user_token>
```

Backend sẽ:

1. Lấy `chargers.price_per_kwh` làm base price.
2. Tính occupancy hiện tại của station.
3. Tìm active pricing rules phù hợp với charger/station/global.
4. Tính final price.
5. Ghi một dòng vào `pricing_calculation_logs`.

Response:

```json
{
  "success": true,
  "data": {
    "logId": "b1a3e4b2-7b8d-4d4a-93b1-d79d3deaa111",
    "stationId": "7a1ad0e0-8e9b-4f1b-9fd2-0d59c9f2aaaa",
    "chargerId": "2b7d98ef-2c6d-45d8-8d20-7ad25f5fbbbb",
    "basePricePerKwh": 3500,
    "finalPricePerKwh": 4600,
    "currency": "VND",
    "isDynamicPricing": true,
    "occupancyRate": 75,
    "timeMultiplier": 1.3,
    "occupancyMultiplier": 1,
    "holidayMultiplier": 1,
    "priceLabel": "PEAK",
    "message": "Đang áp dụng giá PEAK.",
    "appliedRules": [
      {
        "ruleId": "8c4257fd-5992-4726-a083-7867e9c0cccc",
        "type": "TIME_BASED",
        "label": "PEAK",
        "multiplier": 1.3,
        "fixedPricePerKwh": null,
        "reason": "Khung giờ 17:00 - 22:00"
      }
    ],
    "pricingSnapshotJson": "{\"basePricePerKwh\":3500,\"timeMultiplier\":1.3,\"occupancyMultiplier\":1,\"holidayMultiplier\":1,\"occupancyRate\":75,\"finalPricePerKwh\":4600,\"isDynamicPricing\":true,\"rules\":[...]}"
  }
}
```

Gợi ý hiển thị mobile:

- Giá chính: `finalPricePerKwh`.
- Giá gốc nếu cần gạch ngang hoặc ghi chú: `basePricePerKwh`.
- Label chip: `priceLabel`.
- Thông điệp ngắn: `message`.
- Tooltip/detail: `appliedRules[].reason`.

### 2.2. User xem giá các trụ trong một trạm

```http
GET /api/v1/me/stations/{stationId}/chargers/prices
Authorization: Bearer <user_token>
```

Response:

```json
{
  "success": true,
  "data": {
    "stationId": "7a1ad0e0-8e9b-4f1b-9fd2-0d59c9f2aaaa",
    "items": [
      {
        "chargerId": "2b7d98ef-2c6d-45d8-8d20-7ad25f5fbbbb",
        "chargerCode": "CHG_001",
        "displayName": "Trụ 01",
        "status": "AVAILABLE",
        "basePricePerKwh": 3500,
        "finalPricePerKwh": 4600,
        "currency": "VND",
        "priceLabel": "PEAK"
      }
    ]
  }
}
```

Lưu ý: API này tính giá từng charger và cũng tạo pricing log cho từng lần tính.

### 2.3. User tạo phiên sạc

Endpoint hiện tại:

```http
POST /api/v1/charging-sessions
Authorization: Bearer <user_token>
Content-Type: application/json
```

Body:

```json
{
  "chargerId": "2b7d98ef-2c6d-45d8-8d20-7ad25f5fbbbb",
  "targetAmount": 100000,
  "qrCodeData": "Q1|CHG_001|..."
}
```

Field:

| Field | Type | Required | Note |
|---|---:|---:|---|
| `chargerId` | uuid | yes | Trụ muốn sạc |
| `targetAmount` | decimal/null | no | Nếu khác `0`, tối thiểu 100.000 VND |
| `qrCodeData` | string/null | no | QR token nếu app gửi từ flow scan QR |

Response:

```json
{
  "success": true,
  "data": {
    "id": "a580c668-05d3-46a6-8b2e-fb24806dddd1",
    "userId": "e60cfccd-4082-4df3-a08c-15e5fd2eeee2",
    "chargerId": "2b7d98ef-2c6d-45d8-8d20-7ad25f5fbbbb",
    "displayName": "Trụ 01",
    "state": "CREATED",
    "startAt": null,
    "endAt": null,
    "energyKwh": 0,
    "cost": 0,
    "targetAmount": 100000,
    "currency": "VND",
    "appliedPricePerKwh": 4600,
    "pricingSnapshotJson": "{\"basePricePerKwh\":3500,...}",
    "createdAt": "2026-05-22T11:30:00Z",
    "updatedAt": "2026-05-22T11:30:00Z",
    "invoiceId": null
  }
}
```

Quan trọng:

- Backend có tính và lưu giá tại lúc create session.
- Khi gọi START lần đầu, backend sẽ tính lại lần cuối để chốt đúng thời điểm bắt đầu sạc thực tế.
- Mobile nên dùng `appliedPricePerKwh` mới nhất sau create/start hoặc gọi pricing snapshot của session nếu cần.

### 2.4. User bắt đầu sạc

```http
POST /api/v1/charging-sessions/{sessionId}/start
Authorization: Bearer <user_token>
```

Backend sẽ:

1. Kiểm tra session ở trạng thái `CREATED` hoặc `PAUSED`.
2. Nếu `CREATED`, tính lại dynamic price tại thời điểm START.
3. Update `applied_price_per_kwh` và `pricing_snapshot_json`.
4. Queue command START xuống charger.

Response là command response hiện có:

```json
{
  "success": true,
  "data": {
    "id": "5c1a7f64-8203-442a-b10f-f951477fffff",
    "chargerId": "2b7d98ef-2c6d-45d8-8d20-7ad25f5fbbbb",
    "sessionId": "a580c668-05d3-46a6-8b2e-fb24806dddd1",
    "type": "START",
    "status": "QUEUED",
    "requestedAt": "2026-05-22T11:31:00Z",
    "ackedAt": null,
    "failedAt": null,
    "errorMessage": null
  }
}
```

### 2.5. User xem pricing snapshot của session

```http
GET /api/v1/charging-sessions/{sessionId}/pricing
Authorization: Bearer <user_token>
```

Response:

```json
{
  "success": true,
  "data": {
    "sessionId": "a580c668-05d3-46a6-8b2e-fb24806dddd1",
    "appliedPricePerKwh": 4600,
    "pricingSnapshotJson": "{\"basePricePerKwh\":3500,\"timeMultiplier\":1.3,\"occupancyMultiplier\":1,\"holidayMultiplier\":1,\"occupancyRate\":75,\"finalPricePerKwh\":4600,\"isDynamicPricing\":true,\"rules\":[...]}"
  }
}
```

Frontend có thể parse `pricingSnapshotJson` nếu muốn hiển thị breakdown chi tiết.

## 3. Luồng CMS Admin

Yêu cầu auth:

- Hầu hết API pricing admin: `ADMIN, OPERATOR`.
- Pricing logs: chỉ `ADMIN`.

### 3.1. Pricing Rule CRUD

#### List rules

```http
GET /api/v1/admin/pricing-rules
Authorization: Bearer <admin_or_operator_token>
```

Query params:

| Param | Type | Required | Example |
|---|---:|---:|---|
| `ruleType` | enum/null | no | `TIME_BASED` |
| `scopeType` | enum/null | no | `STATION` |
| `stationId` | uuid/null | no | `7a1...` |
| `chargerId` | uuid/null | no | `2b7...` |
| `isActive` | bool/null | no | `true` |
| `page` | int | no | `1` |
| `pageSize` | int | no | `20` |

Example:

```http
GET /api/v1/admin/pricing-rules?ruleType=TIME_BASED&scopeType=STATION&stationId=7a1ad0e0-8e9b-4f1b-9fd2-0d59c9f2aaaa&isActive=true&page=1&pageSize=20
```

Response:

```json
{
  "success": true,
  "data": {
    "page": 1,
    "pageSize": 20,
    "total": 1,
    "items": [
      {
        "id": "8c4257fd-5992-4726-a083-7867e9c0cccc",
        "name": "Giá cao điểm buổi tối",
        "description": "Tăng giá từ 17:00 đến 22:00",
        "ruleType": "TIME_BASED",
        "scopeType": "STATION",
        "stationId": "7a1ad0e0-8e9b-4f1b-9fd2-0d59c9f2aaaa",
        "chargerId": null,
        "priority": 10,
        "multiplier": 1.3,
        "fixedPricePerKwh": null,
        "minPricePerKwh": 2500,
        "maxPricePerKwh": 7000,
        "startAt": "2026-05-01T00:00:00Z",
        "endAt": "2026-12-31T23:59:59Z",
        "isActive": true,
        "createdBy": "11111111-1111-1111-1111-111111111111",
        "createdAt": "2026-05-22T11:30:00Z",
        "updatedAt": "2026-05-22T11:30:00Z",
        "timeWindows": [],
        "occupancyRules": [],
        "holidays": []
      }
    ]
  }
}
```

#### Get one rule

```http
GET /api/v1/admin/pricing-rules/{id}
```

#### Create rule

```http
POST /api/v1/admin/pricing-rules
Content-Type: application/json
```

Body:

```json
{
  "name": "Giá cao điểm buổi tối",
  "description": "Tăng giá từ 17:00 đến 22:00",
  "ruleType": "TIME_BASED",
  "scopeType": "STATION",
  "stationId": "7a1ad0e0-8e9b-4f1b-9fd2-0d59c9f2aaaa",
  "chargerId": null,
  "priority": 10,
  "multiplier": 1.3,
  "fixedPricePerKwh": null,
  "minPricePerKwh": 2500,
  "maxPricePerKwh": 7000,
  "startAt": "2026-05-01T00:00:00Z",
  "endAt": "2026-12-31T23:59:59Z",
  "isActive": true
}
```

#### Update rule

```http
PUT /api/v1/admin/pricing-rules/{id}
Content-Type: application/json
```

Body giống create.

#### Toggle active

```http
PATCH /api/v1/admin/pricing-rules/{id}/active
Content-Type: application/json
```

Body:

```json
{
  "isActive": false
}
```

#### Delete rule

```http
DELETE /api/v1/admin/pricing-rules/{id}
```

#### Clone rule

```http
POST /api/v1/admin/pricing-rules/{id}/clone
Content-Type: application/json
```

Body:

```json
{
  "name": "Copy - Giá cao điểm cuối tuần"
}
```

Rule clone sẽ được tạo với `isActive = false`.

### 3.2. Time Windows

Dùng cho rule `TIME_BASED`.

#### List by rule

```http
GET /api/v1/admin/pricing-rules/{ruleId}/time-windows
```

#### Get one

```http
GET /api/v1/admin/pricing-time-windows/{id}
```

#### Create

```http
POST /api/v1/admin/pricing-rules/{ruleId}/time-windows
Content-Type: application/json
```

Body:

```json
{
  "dayOfWeek": 5,
  "startTime": "17:00:00",
  "endTime": "22:00:00",
  "multiplier": 1.3,
  "fixedPricePerKwh": null,
  "label": "PEAK"
}
```

Field:

| Field | Type | Note |
|---|---:|---|
| `dayOfWeek` | int/null | `0 = Sunday`, `1 = Monday`, ..., `6 = Saturday`; `null` = mọi ngày |
| `startTime` | time | Format `HH:mm:ss` |
| `endTime` | time | Format `HH:mm:ss`; hỗ trợ qua ngày, ví dụ `22:00:00` đến `06:00:00` |
| `multiplier` | decimal | Hệ số nhân |
| `fixedPricePerKwh` | decimal/null | Nếu set, có thể override giá trong khung giờ |
| `label` | string/null | Ví dụ `PEAK`, `OFF_PEAK`, `NORMAL` |

#### Update

```http
PUT /api/v1/admin/pricing-time-windows/{id}
```

Body giống create.

#### Delete

```http
DELETE /api/v1/admin/pricing-time-windows/{id}
```

### 3.3. Occupancy Rules

Dùng cho rule `OCCUPANCY_BASED`.

#### List by rule

```http
GET /api/v1/admin/pricing-rules/{ruleId}/occupancy-rules
```

#### Get one

```http
GET /api/v1/admin/pricing-occupancy-rules/{id}
```

#### Create

```http
POST /api/v1/admin/pricing-rules/{ruleId}/occupancy-rules
Content-Type: application/json
```

Body:

```json
{
  "minOccupancyRate": 70,
  "maxOccupancyRate": 90,
  "multiplier": 1.2,
  "label": "HIGH"
}
```

Occupancy rate tính theo phần trăm:

```text
occupied_or_reserved_chargers / total_active_chargers * 100
```

Backend đang tính:

- Busy statuses: `OCCUPIED`, `RESERVED`
- Active statuses dùng làm mẫu số: `AVAILABLE`, `OCCUPIED`, `RESERVED`

Range match:

```text
minOccupancyRate <= occupancyRate < maxOccupancyRate
```

Riêng `occupancyRate = 100` có thể match rule có `maxOccupancyRate = 100`.

#### Update

```http
PUT /api/v1/admin/pricing-occupancy-rules/{id}
```

Body giống create.

#### Delete

```http
DELETE /api/v1/admin/pricing-occupancy-rules/{id}
```

### 3.4. Holiday Rules

Dùng cho rule `HOLIDAY`.

#### List by rule

```http
GET /api/v1/admin/pricing-rules/{ruleId}/holidays
```

#### Get one

```http
GET /api/v1/admin/pricing-holidays/{id}
```

#### Create

```http
POST /api/v1/admin/pricing-rules/{ruleId}/holidays
Content-Type: application/json
```

Body:

```json
{
  "name": "Lễ 30/4",
  "holidayDate": "2026-04-30",
  "startTime": "00:00:00",
  "endTime": "23:59:59",
  "multiplier": 1.2,
  "fixedPricePerKwh": null
}
```

Field:

| Field | Type | Note |
|---|---:|---|
| `holidayDate` | date | Format `YYYY-MM-DD` |
| `startTime` | time/null | Nếu null thì áp dụng cả ngày |
| `endTime` | time/null | Nếu null thì áp dụng cả ngày |
| `multiplier` | decimal | Hệ số ngày lễ |
| `fixedPricePerKwh` | decimal/null | Giá cố định nếu muốn override |

#### Update

```http
PUT /api/v1/admin/pricing-holidays/{id}
```

Body giống create.

#### Delete

```http
DELETE /api/v1/admin/pricing-holidays/{id}
```

### 3.5. Admin Preview Giá

```http
POST /api/v1/admin/pricing/preview
Authorization: Bearer <admin_or_operator_token>
Content-Type: application/json
```

Body:

```json
{
  "chargerId": "2b7d98ef-2c6d-45d8-8d20-7ad25f5fbbbb",
  "stationId": "7a1ad0e0-8e9b-4f1b-9fd2-0d59c9f2aaaa",
  "at": "2026-05-22T18:30:00Z",
  "userId": "e60cfccd-4082-4df3-a08c-15e5fd2eeee2"
}
```

Field:

| Field | Type | Required | Note |
|---|---:|---:|---|
| `chargerId` | uuid | yes | Trụ cần preview |
| `stationId` | uuid/null | no | Hiện backend lấy station theo charger; field này để frontend gửi theo spec |
| `at` | datetime/null | no | Nếu null dùng thời điểm hiện tại |
| `userId` | uuid/null | no | Nếu null dùng current user; admin có thể truyền userId để log |

Response giống `current-price`.

### 3.6. Pricing Calculation Logs

Chỉ `ADMIN`.

#### List logs

```http
GET /api/v1/admin/pricing-calculation-logs
Authorization: Bearer <admin_token>
```

Query params:

| Param | Type | Required |
|---|---:|---:|
| `stationId` | uuid/null | no |
| `chargerId` | uuid/null | no |
| `userId` | uuid/null | no |
| `fromDate` | datetime/null | no |
| `toDate` | datetime/null | no |
| `page` | int | no |
| `pageSize` | int | no |

Response:

```json
{
  "success": true,
  "data": {
    "page": 1,
    "pageSize": 20,
    "total": 1,
    "items": [
      {
        "id": "b1a3e4b2-7b8d-4d4a-93b1-d79d3deaa111",
        "userId": "e60cfccd-4082-4df3-a08c-15e5fd2eeee2",
        "stationId": "7a1ad0e0-8e9b-4f1b-9fd2-0d59c9f2aaaa",
        "chargerId": "2b7d98ef-2c6d-45d8-8d20-7ad25f5fbbbb",
        "sessionId": "a580c668-05d3-46a6-8b2e-fb24806dddd1",
        "basePricePerKwh": 3500,
        "timeMultiplier": 1.3,
        "occupancyMultiplier": 1,
        "holidayMultiplier": 1,
        "finalPricePerKwh": 4600,
        "occupancyRate": 75,
        "appliedRulesJson": "[{\"ruleId\":\"...\",\"type\":\"TIME_BASED\",\"label\":\"PEAK\",\"multiplier\":1.3,\"fixedPricePerKwh\":null,\"reason\":\"Khung giờ 17:00 - 22:00\"}]",
        "calculatedAt": "2026-05-22T18:30:00Z"
      }
    ]
  }
}
```

#### Get one log

```http
GET /api/v1/admin/pricing-calculation-logs/{id}
```

### 3.7. Bật/Tắt Dynamic Pricing

#### Station

```http
PATCH /api/v1/admin/stations/{stationId}/dynamic-pricing
Content-Type: application/json
```

Body:

```json
{
  "enabled": true
}
```

#### Charger

```http
PATCH /api/v1/admin/chargers/{chargerId}/dynamic-pricing
Content-Type: application/json
```

Body:

```json
{
  "enabled": false
}
```

Nếu station hoặc charger tắt dynamic pricing, backend sẽ dùng base price và không áp rule multiplier. API vẫn trả `isDynamicPricing = false`.

## 4. Type Và Enum

### 4.1. PricingRuleType

```text
TIME_BASED
OCCUPANCY_BASED
HOLIDAY
MANUAL_OVERRIDE
```

Ý nghĩa:

| Type | Ý nghĩa |
|---|---|
| `TIME_BASED` | Rule theo khung giờ |
| `OCCUPANCY_BASED` | Rule theo tỷ lệ bận của station |
| `HOLIDAY` | Rule theo ngày lễ/ngày đặc biệt |
| `MANUAL_OVERRIDE` | Rule set giá cố định bằng `fixedPricePerKwh` |

### 4.2. PricingScopeType

```text
GLOBAL
STATION
CHARGER
```

Ý nghĩa:

| Scope | Required field |
|---|---|
| `GLOBAL` | Không set `stationId`, không set `chargerId` |
| `STATION` | Set `stationId`, `chargerId = null` |
| `CHARGER` | Set `chargerId` |

### 4.3. ChargerStatus

```text
AVAILABLE
OCCUPIED
OFFLINE
FAULT
MAINTENANCE
RESERVED
```

Trong occupancy pricing:

- `OCCUPIED`, `RESERVED` được xem là bận.
- `AVAILABLE`, `OCCUPIED`, `RESERVED` được xem là active chargers.
- `OFFLINE`, `FAULT`, `MAINTENANCE` không nằm trong mẫu số occupancy.

### 4.4. SessionState

```text
CREATED
RUNNING
PAUSED
STOPPED
BILLED
COMPLETE
FAILED
CANCALLED
```

Liên quan Dynamic Pricing:

- `CREATED`: session đã tạo, có thể đã có giá estimate/snapshot lúc tạo.
- START từ `CREATED`: backend chốt lại `appliedPricePerKwh`.
- `RUNNING`/`PAUSED`: telemetry cost dùng `appliedPricePerKwh`.
- `BILLED`: invoice đã tạo, amount dựa trên giá đã chốt.

## 5. Database Tables

### 5.1. `pricing_rules`

| Column | Type | Note |
|---|---|---|
| `id` | uuid | PK |
| `name` | varchar(255) | Tên rule |
| `description` | text/null | Mô tả |
| `rule_type` | varchar(50) | `PricingRuleType` |
| `scope_type` | varchar(50) | `PricingScopeType` |
| `station_id` | uuid/null | FK stations |
| `charger_id` | uuid/null | FK chargers |
| `priority` | int | Rule priority, số lớn ưu tiên hơn |
| `multiplier` | numeric(8,4)/null | Hệ số mặc định của rule |
| `fixed_price_per_kwh` | numeric(12,2)/null | Giá cố định |
| `min_price_per_kwh` | numeric(12,2)/null | Clamp min |
| `max_price_per_kwh` | numeric(12,2)/null | Clamp max |
| `start_at` | timestamptz/null | Bắt đầu hiệu lực |
| `end_at` | timestamptz/null | Kết thúc hiệu lực |
| `is_active` | bool | Rule active |
| `created_by` | uuid/null | Admin tạo |
| `created_at` | timestamptz | Ngày tạo |
| `updated_at` | timestamptz/null | Ngày cập nhật |

### 5.2. `pricing_time_windows`

| Column | Type | Note |
|---|---|---|
| `id` | uuid | PK |
| `pricing_rule_id` | uuid | FK pricing_rules |
| `day_of_week` | int/null | 0-6, null = mọi ngày |
| `start_time` | time | Giờ bắt đầu |
| `end_time` | time | Giờ kết thúc |
| `multiplier` | numeric(8,4) | Hệ số |
| `fixed_price_per_kwh` | numeric(12,2)/null | Giá cố định |
| `label` | varchar(100)/null | `PEAK`, `OFF_PEAK`, ... |

### 5.3. `pricing_occupancy_rules`

| Column | Type | Note |
|---|---|---|
| `id` | uuid | PK |
| `pricing_rule_id` | uuid | FK pricing_rules |
| `min_occupancy_rate` | numeric(5,2) | Từ % |
| `max_occupancy_rate` | numeric(5,2) | Đến % |
| `multiplier` | numeric(8,4) | Hệ số |
| `label` | varchar(100)/null | `LOW`, `MEDIUM`, `HIGH`, `FULL` |

### 5.4. `pricing_holidays`

| Column | Type | Note |
|---|---|---|
| `id` | uuid | PK |
| `pricing_rule_id` | uuid | FK pricing_rules |
| `name` | varchar(255) | Tên ngày lễ/campaign |
| `holiday_date` | date | Ngày áp dụng |
| `start_time` | time/null | Giờ bắt đầu |
| `end_time` | time/null | Giờ kết thúc |
| `multiplier` | numeric(8,4) | Hệ số |
| `fixed_price_per_kwh` | numeric(12,2)/null | Giá cố định |

### 5.5. `pricing_calculation_logs`

| Column | Type | Note |
|---|---|---|
| `id` | uuid | PK |
| `user_id` | uuid | User request |
| `station_id` | uuid | Station |
| `charger_id` | uuid | Charger |
| `session_id` | uuid/null | Có sau khi gắn vào charging session |
| `base_price_per_kwh` | numeric(12,2) | Giá gốc |
| `time_multiplier` | numeric(8,4) | Hệ số giờ |
| `occupancy_multiplier` | numeric(8,4) | Hệ số occupancy |
| `holiday_multiplier` | numeric(8,4) | Hệ số holiday |
| `final_price_per_kwh` | numeric(12,2) | Giá cuối |
| `occupancy_rate` | numeric(5,2) | % station occupancy |
| `applied_rules_json` | jsonb | Rules đã áp dụng |
| `calculated_at` | timestamptz | Thời điểm tính |

### 5.6. Bảng hiện có được cập nhật

`charging_sessions`:

| Column | Type | Note |
|---|---|---|
| `applied_price_per_kwh` | numeric(12,2)/null | Giá/kWh chốt cho session |
| `pricing_snapshot_json` | jsonb/null | Snapshot pricing lúc chốt |

`chargers`:

| Column | Type | Note |
|---|---|---|
| `dynamic_pricing_enabled` | bool | Default true |

`stations`:

| Column | Type | Note |
|---|---|---|
| `dynamic_pricing_enabled` | bool | Default true |

## 6. Rule Priority Và Cách Áp Dụng

Backend lấy active rules theo:

- Rule đang `isActive = true`.
- `startAt <= at` nếu có `startAt`.
- `endAt >= at` nếu có `endAt`.
- Scope match:
  - `GLOBAL`
  - `STATION` cùng station
  - `CHARGER` cùng charger

Rules được sort:

```text
priority DESC, createdAt DESC
```

Mỗi nhóm rule lấy rule match đầu tiên:

- 1 time rule
- 1 occupancy rule
- 1 holiday rule
- 1 manual override rule

`MANUAL_OVERRIDE` có `fixedPricePerKwh` sẽ override công thức nhân hệ số.

`minPricePerKwh` và `maxPricePerKwh` được collect từ các rule active match scope/time range. Nếu nhiều rule có min/max:

- Min dùng giá trị lớn nhất.
- Max dùng giá trị nhỏ nhất.

## 7. Error Cases Frontend Cần Xử Lý

Một số lỗi phổ biến:

```json
{
  "success": false,
  "message": "Pricing rule không tồn tại.",
  "errorCode": "NOT_FOUND"
}
```

```json
{
  "success": false,
  "message": "stationId là bắt buộc với scope STATION.",
  "errorCode": "ERROR"
}
```

```json
{
  "success": false,
  "message": "chargerId là bắt buộc với scope CHARGER.",
  "errorCode": "ERROR"
}
```

```json
{
  "success": false,
  "message": "multiplier phải lớn hơn 0.",
  "errorCode": "ERROR"
}
```

## 8. Checklist Tích Hợp CMS

CMS nên có các màn:

1. Pricing rules list:
   - Filter `ruleType`, `scopeType`, `stationId`, `chargerId`, `isActive`.
   - Hiển thị priority, active, time range, scope.
2. Pricing rule form:
   - Dynamic fields theo `scopeType`.
   - Dynamic sections theo `ruleType`.
3. Time windows tab:
   - Chỉ dùng cho `TIME_BASED`.
4. Occupancy rules tab:
   - Chỉ dùng cho `OCCUPANCY_BASED`.
5. Holidays tab:
   - Chỉ dùng cho `HOLIDAY`.
6. Preview pricing:
   - Chọn charger và thời điểm.
   - Hiển thị final price, multipliers, applied rules.
7. Pricing logs:
   - Chỉ admin.
   - Filter theo station/charger/user/date.
8. Toggle dynamic pricing:
   - Station level.
   - Charger level.

## 9. Checklist Tích Hợp Mobile

Mobile nên dùng:

1. Trước khi user bắt đầu sạc:
   - Gọi `GET /api/v1/me/chargers/{chargerId}/current-price`.
   - Hiển thị `finalPricePerKwh`, `priceLabel`, `message`.
2. Khi xem station detail:
   - Gọi `GET /api/v1/me/stations/{stationId}/chargers/prices`.
3. Khi tạo session:
   - Đọc `appliedPricePerKwh` trong response create session.
4. Sau khi START:
   - Nếu cần chắc chắn giá đã chốt cuối cùng, gọi `GET /api/v1/charging-sessions/{sessionId}/pricing`.
5. Trong màn hình session detail/invoice:
   - Hiển thị `appliedPricePerKwh`.
   - Parse `pricingSnapshotJson` nếu cần breakdown minh bạch.

## 10. Endpoint Summary

### Mobile/User

| Method | Endpoint | Auth |
|---|---|---|
| GET | `/api/v1/me/chargers/{chargerId}/current-price` | USER |
| GET | `/api/v1/me/stations/{stationId}/chargers/prices` | USER |
| POST | `/api/v1/charging-sessions` | USER/ADMIN/OPERATOR |
| POST | `/api/v1/charging-sessions/{sessionId}/start` | USER/ADMIN/OPERATOR |
| GET | `/api/v1/charging-sessions/{sessionId}/pricing` | USER/ADMIN/OPERATOR |

### CMS/Admin

| Method | Endpoint | Auth |
|---|---|---|
| GET | `/api/v1/admin/pricing-rules` | ADMIN/OPERATOR |
| GET | `/api/v1/admin/pricing-rules/{id}` | ADMIN/OPERATOR |
| POST | `/api/v1/admin/pricing-rules` | ADMIN/OPERATOR |
| PUT | `/api/v1/admin/pricing-rules/{id}` | ADMIN/OPERATOR |
| PATCH | `/api/v1/admin/pricing-rules/{id}/active` | ADMIN/OPERATOR |
| DELETE | `/api/v1/admin/pricing-rules/{id}` | ADMIN/OPERATOR |
| POST | `/api/v1/admin/pricing-rules/{id}/clone` | ADMIN/OPERATOR |
| GET | `/api/v1/admin/pricing-rules/{ruleId}/time-windows` | ADMIN/OPERATOR |
| GET | `/api/v1/admin/pricing-time-windows/{id}` | ADMIN/OPERATOR |
| POST | `/api/v1/admin/pricing-rules/{ruleId}/time-windows` | ADMIN/OPERATOR |
| PUT | `/api/v1/admin/pricing-time-windows/{id}` | ADMIN/OPERATOR |
| DELETE | `/api/v1/admin/pricing-time-windows/{id}` | ADMIN/OPERATOR |
| GET | `/api/v1/admin/pricing-rules/{ruleId}/occupancy-rules` | ADMIN/OPERATOR |
| GET | `/api/v1/admin/pricing-occupancy-rules/{id}` | ADMIN/OPERATOR |
| POST | `/api/v1/admin/pricing-rules/{ruleId}/occupancy-rules` | ADMIN/OPERATOR |
| PUT | `/api/v1/admin/pricing-occupancy-rules/{id}` | ADMIN/OPERATOR |
| DELETE | `/api/v1/admin/pricing-occupancy-rules/{id}` | ADMIN/OPERATOR |
| GET | `/api/v1/admin/pricing-rules/{ruleId}/holidays` | ADMIN/OPERATOR |
| GET | `/api/v1/admin/pricing-holidays/{id}` | ADMIN/OPERATOR |
| POST | `/api/v1/admin/pricing-rules/{ruleId}/holidays` | ADMIN/OPERATOR |
| PUT | `/api/v1/admin/pricing-holidays/{id}` | ADMIN/OPERATOR |
| DELETE | `/api/v1/admin/pricing-holidays/{id}` | ADMIN/OPERATOR |
| POST | `/api/v1/admin/pricing/preview` | ADMIN/OPERATOR |
| GET | `/api/v1/admin/pricing-calculation-logs` | ADMIN |
| GET | `/api/v1/admin/pricing-calculation-logs/{id}` | ADMIN |
| PATCH | `/api/v1/admin/stations/{stationId}/dynamic-pricing` | ADMIN/OPERATOR |
| PATCH | `/api/v1/admin/chargers/{chargerId}/dynamic-pricing` | ADMIN/OPERATOR |
