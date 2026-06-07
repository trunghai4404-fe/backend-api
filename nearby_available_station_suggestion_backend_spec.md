# Đặc tả nghiệp vụ Backend: Gợi ý trạm sạc khả dụng gần người dùng

## 1. Tổng quan chức năng

Chức năng **gợi ý trạm sạc khả dụng gần người dùng** được xây dựng nhằm hỗ trợ người dùng nhanh chóng tìm được trạm sạc còn trụ trống trong phạm vi gần vị trí hiện tại. Khi người dùng mở ứng dụng hoặc cập nhật vị trí, hệ thống sẽ kiểm tra các trạm sạc đang hoạt động, tính khoảng cách từ người dùng đến trạm và xác định số lượng trụ sạc đang ở trạng thái `AVAILABLE`.

Nếu thỏa các điều kiện nghiệp vụ như người dùng đã bật nhận thông báo, có FCM token hợp lệ, chưa có phiên sạc hoặc đặt chỗ đang hoạt động và chưa nhận thông báo tương tự trong khoảng thời gian giới hạn, hệ thống sẽ tạo thông báo và gửi realtime đến thiết bị người dùng. Khi người dùng nhấn vào thông báo, ứng dụng sẽ điều hướng đến màn hình chi tiết trạm sạc để người dùng có thể xem thông tin hoặc đặt chỗ trụ sạc.

Chức năng này **không yêu cầu người dùng chủ động chọn chức năng gợi ý**. Hệ thống chỉ dựa trên việc người dùng mở ứng dụng hoặc cập nhật vị trí để tự kiểm tra điều kiện và gửi thông báo nếu phù hợp.

---

## 2. Mục tiêu nghiệp vụ

Chức năng được triển khai nhằm đạt các mục tiêu sau:

- Hỗ trợ người dùng nhanh chóng tìm thấy trạm sạc còn trụ khả dụng gần vị trí hiện tại.
- Tăng khả năng sử dụng các trụ sạc đang ở trạng thái rảnh.
- Giảm thao tác thủ công khi người dùng cần tìm kiếm trạm sạc.
- Tận dụng dữ liệu vị trí, trạng thái trụ sạc và hệ thống thông báo để cải thiện trải nghiệm người dùng.
- Không gửi thông báo quá nhiều nhằm tránh gây phiền cho người dùng.

---

## 3. Phạm vi chức năng

### 3.1. Phạm vi backend

Backend chịu trách nhiệm:

- Nhận vị trí hiện tại của người dùng từ mobile app.
- Lưu hoặc cập nhật vị trí gần nhất của người dùng.
- Kiểm tra điều kiện nghiệp vụ trước khi gửi thông báo.
- Tìm trạm sạc đang hoạt động gần vị trí người dùng.
- Xác định số lượng trụ sạc còn khả dụng.
- Chống gửi trùng hoặc spam thông báo.
- Tạo bản ghi thông báo trong database.
- Gửi push notification thông qua Firebase Cloud Messaging.
- Trả kết quả xử lý cho mobile app.

### 3.2. Phạm vi mobile app

Mobile app chịu trách nhiệm:

- Xin quyền truy cập vị trí người dùng.
- Xin quyền nhận thông báo.
- Gửi vị trí hiện tại lên backend khi người dùng mở ứng dụng hoặc khi vị trí được cập nhật.
- Nhận notification từ FCM.
- Điều hướng đến màn hình chi tiết trạm sạc khi người dùng nhấn vào thông báo.

---

## 4. Tác nhân tham gia

| Tác nhân | Vai trò |
|---|---|
| Người dùng | Mở ứng dụng, cấp quyền vị trí/thông báo và nhận gợi ý trạm sạc |
| Mobile App | Gửi vị trí người dùng lên backend và nhận notification |
| Backend API | Tiếp nhận vị trí, xử lý nghiệp vụ và điều phối các service |
| Station Service | Tìm kiếm trạm sạc gần người dùng và kiểm tra trụ khả dụng |
| Notification Service | Tạo thông báo và gửi FCM |
| Database | Lưu vị trí người dùng, log gợi ý, notification và dữ liệu trạm/trụ |
| Firebase Cloud Messaging | Gửi push notification đến thiết bị người dùng |

---

## 5. Điều kiện kích hoạt

Backend thực hiện kiểm tra gợi ý trạm sạc khi một trong các sự kiện sau xảy ra:

| Sự kiện | Mô tả |
|---|---|
| Người dùng mở ứng dụng | Mobile app lấy vị trí hiện tại và gửi lên backend |
| Người dùng cập nhật vị trí | Mobile app gửi vị trí mới khi người dùng di chuyển hoặc app refresh vị trí |
| Người dùng đăng nhập lại | Sau khi đăng nhập thành công, app gửi vị trí gần nhất nếu có quyền location |
| FCM token được cập nhật | Backend có thể kiểm tra khả năng nhận notification sau khi thiết bị có token hợp lệ |

Trong phạm vi triển khai ban đầu, khuyến nghị chỉ xử lý khi **mobile app gửi vị trí lên backend**. Không nên dùng background location ở giai đoạn đầu để giảm độ phức tạp liên quan đến quyền nền, pin và chính sách hệ điều hành.

---

## 6. Điều kiện gửi notification

Backend chỉ gửi notification khi thỏa toàn bộ điều kiện sau:

| Mã | Điều kiện | Mô tả |
|---|---|---|
| R1 | Người dùng đã đăng nhập | Request phải có userId hợp lệ từ JWT |
| R2 | Người dùng đang hoạt động | Tài khoản user phải có trạng thái active |
| R3 | Có FCM token hợp lệ | User phải có ít nhất một thiết bị có FCM token còn hoạt động |
| R4 | Người dùng đã bật nhận thông báo | Không gửi nếu user tắt notification hoặc tắt nhóm gợi ý trạm |
| R5 | Vị trí hợp lệ | Latitude/longitude phải hợp lệ và có độ chính xác chấp nhận được |
| R6 | Không có phiên sạc đang chạy | Không gửi nếu user đang có session `RUNNING` hoặc `PAUSED` |
| R7 | Không có booking đang hiệu lực | Không gửi nếu user đang có booking `Pending` hoặc `Active` |
| R8 | Có trạm sạc gần user | Trạm phải nằm trong bán kính cấu hình, ví dụ 5 km |
| R9 | Trạm đang hoạt động | `stations.status = ACTIVE` |
| R10 | Có trụ sạc khả dụng | Trạm phải có ít nhất một trụ `AVAILABLE` |
| R11 | Không spam thông báo | Không gửi quá 1 thông báo trong khoảng thời gian ngắn, ví dụ 15 phút |
| R12 | Không gửi lặp cùng trạm | Không gửi lại cùng một trạm trong khoảng thời gian giới hạn, ví dụ 60 phút |

---

## 7. Luồng nghiệp vụ tổng quát

```text
Mobile App lấy vị trí người dùng
        ↓
Mobile App gửi vị trí lên Backend
        ↓
Backend xác thực người dùng từ JWT
        ↓
Backend lưu vị trí gần nhất của người dùng
        ↓
Backend kiểm tra trạng thái người dùng
        ↓
Backend tìm trạm ACTIVE gần vị trí hiện tại
        ↓
Backend kiểm tra số lượng trụ AVAILABLE
        ↓
Backend kiểm tra lịch sử notification để chống spam
        ↓
Nếu hợp lệ, Backend tạo notification
        ↓
Backend gửi push notification qua FCM
        ↓
Người dùng nhận thông báo
        ↓
Người dùng nhấn thông báo
        ↓
Mobile App mở màn hình chi tiết trạm sạc
```

---

## 8. Luồng xử lý backend chi tiết

### Bước 1: Nhận vị trí từ mobile app

Mobile app gọi API cập nhật vị trí:

```http
POST /api/v1/me/location
Authorization: Bearer <access_token>
Content-Type: application/json
```

Request body:

```json
{
  "latitude": 10.762622,
  "longitude": 106.660172,
  "accuracy": 20,
  "source": "APP_OPEN"
}
```

Backend cần validate:

- `latitude` nằm trong khoảng `-90` đến `90`.
- `longitude` nằm trong khoảng `-180` đến `180`.
- `accuracy` không quá lớn, ví dụ `<= 1000m`.
- User phải lấy từ JWT, không lấy userId từ body.

### Bước 2: Lưu vị trí gần nhất của người dùng

Backend tạo hoặc cập nhật bản ghi vị trí mới nhất của người dùng trong bảng `user_locations`.

Nếu đã có vị trí trước đó, backend cập nhật:

- `latitude`
- `longitude`
- `accuracy`
- `source`
- `updated_at`

Nếu chưa có, backend tạo mới bản ghi.

### Bước 3: Kiểm tra điều kiện người dùng

Backend kiểm tra:

- User có đang active không.
- User có FCM token hợp lệ không.
- User có bật nhận notification không.
- User có đang có phiên sạc `RUNNING` hoặc `PAUSED` không.
- User có booking `Pending` hoặc `Active` không.

Nếu không thỏa, backend dừng xử lý gợi ý và trả response thành công nhưng không gửi notification.

### Bước 4: Tìm trạm sạc phù hợp

Backend truy vấn danh sách trạm sạc thỏa điều kiện:

- Trạm có trạng thái `ACTIVE`.
- Trạm có tọa độ hợp lệ.
- Khoảng cách từ vị trí user đến trạm nhỏ hơn hoặc bằng bán kính cấu hình.
- Trạm có ít nhất một trụ sạc `AVAILABLE`.

Tiêu chí sắp xếp:

1. Ưu tiên trạm gần nhất.
2. Nếu khoảng cách tương đương, ưu tiên trạm có nhiều trụ `AVAILABLE` hơn.
3. Nếu vẫn bằng nhau, ưu tiên trạm có công suất trụ cao hơn hoặc trạng thái cập nhật mới hơn.

### Bước 5: Kiểm tra chống spam

Backend kiểm tra bảng `station_suggestion_logs`:

- Không gửi nếu user đã nhận bất kỳ gợi ý nào trong vòng 15 phút.
- Không gửi nếu user đã nhận gợi ý cùng trạm trong vòng 60 phút.
- Có thể không gửi nếu user đã dismiss hoặc không tương tác nhiều lần gần đây.

Nếu vi phạm rule chống spam, backend không gửi notification.

### Bước 6: Tạo notification

Backend tạo bản ghi trong bảng `notifications`.

Gợi ý nội dung:

```text
Title:
Có trạm sạc khả dụng gần bạn

Body:
Trạm {stationName} còn {availableChargers} trụ sạc trống, cách bạn khoảng {distanceKm} km.
```

Notification type:

```text
NEARBY_AVAILABLE_STATION
```

Data payload:

```json
{
  "type": "NEARBY_AVAILABLE_STATION",
  "stationId": "station_uuid",
  "stationName": "Trạm sạc Quận 1",
  "distanceKm": "1.2",
  "availableChargers": "3",
  "targetScreen": "StationDetail"
}
```

### Bước 7: Gửi FCM

Notification Service lấy danh sách FCM token của user từ bảng `user_devices`, sau đó gửi push notification qua Firebase Cloud Messaging.

Nếu gửi thành công, cập nhật:

- `notifications.is_sent = true`
- `notifications.sent_at = now`

Nếu thất bại, lưu trạng thái lỗi hoặc log lỗi để kiểm tra sau.

### Bước 8: Lưu log gợi ý

Backend tạo bản ghi trong bảng `station_suggestion_logs` để phục vụ chống spam và thống kê.

Thông tin cần lưu:

- `user_id`
- `station_id`
- `notification_id`
- `user_lat`
- `user_lng`
- `distance_km`
- `available_chargers`
- `sent_at`
- `status = SENT`

---

## 9. API đề xuất

### 9.1. Cập nhật vị trí người dùng

```http
POST /api/v1/me/location
```

Request:

```json
{
  "latitude": 10.762622,
  "longitude": 106.660172,
  "accuracy": 20,
  "source": "APP_OPEN"
}
```

Response khi có gửi gợi ý:

```json
{
  "success": true,
  "suggestionSent": true,
  "station": {
    "id": "station_uuid",
    "name": "Trạm sạc Quận 1",
    "distanceKm": 1.2,
    "availableChargers": 3
  }
}
```

Response khi không gửi gợi ý:

```json
{
  "success": true,
  "suggestionSent": false,
  "reason": "NO_AVAILABLE_STATION"
}
```

Các mã reason đề xuất:

| Reason | Mô tả |
|---|---|
| `LOCATION_INVALID` | Tọa độ không hợp lệ |
| `USER_NOT_ACTIVE` | Người dùng bị khóa hoặc không hoạt động |
| `NOTIFICATION_DISABLED` | Người dùng chưa bật thông báo |
| `NO_FCM_TOKEN` | Không có thiết bị nhận thông báo |
| `HAS_ACTIVE_SESSION` | Người dùng đang có phiên sạc |
| `HAS_ACTIVE_BOOKING` | Người dùng đang có đặt chỗ |
| `NO_AVAILABLE_STATION` | Không có trạm phù hợp |
| `RATE_LIMITED` | Bị giới hạn do chống spam |
| `SAME_STATION_RECENTLY_SENT` | Trạm này vừa được gợi ý gần đây |

---

## 10. Database đề xuất

### 10.1. Bảng `user_locations`

Mục đích: Lưu vị trí gần nhất của người dùng.

| Tên trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|---|---|---|---|
| `id` | `uuid` | PK | Định danh bản ghi vị trí |
| `user_id` | `uuid` | FK, Unique | Người dùng sở hữu vị trí |
| `latitude` | `numeric(10,6)` | Not Null | Vĩ độ |
| `longitude` | `numeric(10,6)` | Not Null | Kinh độ |
| `accuracy` | `numeric(10,2)` | Nullable | Độ chính xác GPS, đơn vị mét |
| `source` | `varchar(50)` | Not Null | Nguồn cập nhật: `APP_OPEN`, `LOCATION_UPDATE`, `MANUAL_REFRESH` |
| `updated_at` | `timestamptz` | Not Null | Thời điểm cập nhật vị trí |

### 10.2. Bảng `station_suggestion_logs`

Mục đích: Lưu lịch sử gợi ý trạm để chống spam, thống kê và đối soát notification.

| Tên trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|---|---|---|---|
| `id` | `uuid` | PK | Định danh log gợi ý |
| `user_id` | `uuid` | FK | Người dùng nhận gợi ý |
| `station_id` | `uuid` | FK | Trạm sạc được gợi ý |
| `notification_id` | `uuid` | Nullable, FK | Thông báo đã tạo |
| `user_latitude` | `numeric(10,6)` | Not Null | Vĩ độ người dùng tại thời điểm gửi |
| `user_longitude` | `numeric(10,6)` | Not Null | Kinh độ người dùng tại thời điểm gửi |
| `distance_km` | `numeric(10,2)` | Not Null | Khoảng cách đến trạm |
| `available_chargers` | `integer` | Not Null | Số lượng trụ khả dụng tại thời điểm gửi |
| `status` | `varchar(50)` | Not Null | `SENT`, `OPENED`, `DISMISSED`, `FAILED` |
| `sent_at` | `timestamptz` | Not Null | Thời điểm gửi gợi ý |
| `opened_at` | `timestamptz` | Nullable | Thời điểm người dùng mở notification |

### 10.3. Bổ sung vào bảng `notifications`

Nếu hệ thống đã có bảng `notifications`, cần đảm bảo có các trường:

| Tên trường | Ý nghĩa |
|---|---|
| `type` | Loại thông báo, thêm `NEARBY_AVAILABLE_STATION` |
| `data` | JSON chứa `stationId`, `distanceKm`, `availableChargers` |
| `is_sent` | Trạng thái đã gửi FCM |
| `sent_at` | Thời điểm gửi |
| `user_id` | Người nhận thông báo |

### 10.4. Bổ sung cấu hình người dùng

Nếu muốn người dùng có thể bật/tắt nhóm thông báo gợi ý trạm, có thể thêm một trong hai cách:

Cách 1: Thêm vào bảng `users`:

```text
nearby_station_suggestion_enabled boolean default true
```

Cách 2: Tạo bảng riêng `user_notification_preferences`:

| Tên trường | Kiểu dữ liệu | Mô tả |
|---|---|---|
| `id` | `uuid` | Khóa chính |
| `user_id` | `uuid` | Người dùng |
| `nearby_station_suggestion_enabled` | `boolean` | Bật/tắt gợi ý trạm gần |
| `promotion_enabled` | `boolean` | Bật/tắt khuyến mãi |
| `session_enabled` | `boolean` | Bật/tắt thông báo phiên sạc |
| `payment_enabled` | `boolean` | Bật/tắt thông báo thanh toán |
| `updated_at` | `timestamptz` | Thời điểm cập nhật |

Khuyến nghị: nếu hệ thống chỉ cần một cài đặt đơn giản, có thể thêm trực tiếp vào `users`. Nếu sau này cần nhiều nhóm thông báo, nên tạo bảng `user_notification_preferences`.

---

## 11. Công thức tính khoảng cách

Backend có thể tính khoảng cách giữa người dùng và trạm sạc bằng công thức Haversine.

Input:

- `userLat`
- `userLng`
- `stationLat`
- `stationLng`

Output:

- `distanceKm`

Pseudo-code:

```text
distanceKm = Haversine(userLat, userLng, stationLat, stationLng)
```

Nếu dùng PostgreSQL, có thể tính bằng SQL hoặc tính trong service layer. Với phạm vi đồ án, có thể lấy danh sách trạm có tọa độ rồi tính trong backend service.

---

## 12. Cấu hình hệ thống đề xuất

Thêm vào `appsettings.json`:

```json
{
  "StationSuggestion": {
    "Enabled": true,
    "RadiusKm": 5,
    "MinLocationAccuracyMeters": 1000,
    "GlobalCooldownMinutes": 15,
    "SameStationCooldownMinutes": 60,
    "MaxSuggestionPerDay": 10
  }
}
```

Ý nghĩa:

| Cấu hình | Mô tả |
|---|---|
| `Enabled` | Bật/tắt toàn bộ chức năng |
| `RadiusKm` | Bán kính tìm trạm |
| `MinLocationAccuracyMeters` | Độ chính xác vị trí tối đa được chấp nhận |
| `GlobalCooldownMinutes` | Thời gian tối thiểu giữa hai thông báo bất kỳ |
| `SameStationCooldownMinutes` | Thời gian tối thiểu trước khi gợi ý lại cùng một trạm |
| `MaxSuggestionPerDay` | Số thông báo tối đa mỗi ngày cho một user |

---

## 13. Service backend đề xuất

### 13.1. `UserLocationService`

Nhiệm vụ:

- Validate tọa độ.
- Tạo hoặc cập nhật vị trí gần nhất của user.
- Gọi service gợi ý trạm sau khi cập nhật vị trí.

Method đề xuất:

```csharp
Task<UpdateUserLocationResult> UpdateLocationAsync(Guid userId, UpdateUserLocationRequest request);
```

### 13.2. `StationSuggestionService`

Nhiệm vụ:

- Kiểm tra điều kiện user.
- Tìm trạm phù hợp.
- Kiểm tra chống spam.
- Tạo notification và log gợi ý.

Method đề xuất:

```csharp
Task<StationSuggestionResult> TrySuggestNearbyAvailableStationAsync(Guid userId, decimal latitude, decimal longitude);
```

### 13.3. `NotificationService`

Nhiệm vụ:

- Tạo bản ghi notification.
- Gửi FCM.
- Cập nhật trạng thái gửi.

Method đề xuất:

```csharp
Task<Guid> SendNearbyStationSuggestionAsync(Guid userId, NearbyStationSuggestionDto dto);
```

---

## 14. Pseudo-code xử lý chính

```csharp
public async Task<UpdateUserLocationResult> UpdateLocationAsync(Guid userId, UpdateUserLocationRequest request)
{
    ValidateLocation(request);

    await _userLocationRepository.UpsertAsync(userId, request.Latitude, request.Longitude, request.Accuracy, request.Source);

    var suggestionResult = await _stationSuggestionService
        .TrySuggestNearbyAvailableStationAsync(userId, request.Latitude, request.Longitude);

    return new UpdateUserLocationResult
    {
        Success = true,
        SuggestionSent = suggestionResult.Sent,
        Reason = suggestionResult.Reason,
        Station = suggestionResult.Station
    };
}
```

```csharp
public async Task<StationSuggestionResult> TrySuggestNearbyAvailableStationAsync(Guid userId, decimal lat, decimal lng)
{
    if (!await IsUserEligibleAsync(userId))
        return NotSent("USER_NOT_ELIGIBLE");

    if (await HasActiveSessionAsync(userId))
        return NotSent("HAS_ACTIVE_SESSION");

    if (await HasActiveBookingAsync(userId))
        return NotSent("HAS_ACTIVE_BOOKING");

    if (await IsRateLimitedAsync(userId))
        return NotSent("RATE_LIMITED");

    var station = await FindNearestAvailableStationAsync(lat, lng);

    if (station == null)
        return NotSent("NO_AVAILABLE_STATION");

    if (await WasSameStationRecentlySentAsync(userId, station.Id))
        return NotSent("SAME_STATION_RECENTLY_SENT");

    var notificationId = await _notificationService.SendNearbyStationSuggestionAsync(userId, station);

    await _suggestionLogRepository.CreateAsync(userId, station, notificationId);

    return Sent(station);
}
```

---

## 15. Nội dung notification

### Title

```text
Có trạm sạc khả dụng gần bạn
```

### Body

```text
{StationName} còn {AvailableChargers} trụ sạc trống, cách bạn khoảng {DistanceKm} km.
```

### FCM data payload

```json
{
  "type": "NEARBY_AVAILABLE_STATION",
  "stationId": "b4bb4e82-6f8b-48f4-a9cf-2fd781c45609",
  "distanceKm": "1.2",
  "availableChargers": "3",
  "targetScreen": "StationDetail"
}
```

### Mobile click behavior

Khi người dùng nhấn notification, app điều hướng đến:

```text
/stations/{stationId}
```

hoặc route tương ứng trong Expo Router:

```text
/station-detail/[id]
```

---

## 16. Activity Diagram

```mermaid
flowchart TD
    A[Người dùng mở app hoặc cập nhật vị trí] --> B[Mobile lấy vị trí hiện tại]
    B --> C[Gửi vị trí lên Backend]
    C --> D[Backend validate vị trí]
    D --> E[Lưu vị trí gần nhất]
    E --> F[Kiểm tra trạng thái user]
    F --> G{User hợp lệ?}
    G -- Không --> H[Không gửi notification]
    G -- Có --> I[Kiểm tra session và booking active]
    I --> J{User đang bận?}
    J -- Có --> H
    J -- Không --> K[Tìm trạm ACTIVE gần user]
    K --> L{Có trụ AVAILABLE?}
    L -- Không --> H
    L -- Có --> M[Kiểm tra chống spam]
    M --> N{Được phép gửi?}
    N -- Không --> H
    N -- Có --> O[Tạo notification]
    O --> P[Gửi FCM]
    P --> Q[Lưu log gợi ý]
    Q --> R[Người dùng nhận notification]
    R --> S[Nhấn notification và mở chi tiết trạm]
```

---

## 17. Sequence Diagram

```mermaid
sequenceDiagram
    autonumber
    actor User as User
    participant App as Mobile App
    participant API as Backend API
    participant LocationSvc as User Location Service
    participant SuggestionSvc as Station Suggestion Service
    participant NotiSvc as Notification Service
    participant DB as PostgreSQL
    participant FCM as Firebase Cloud Messaging

    User->>App: Open app or update location
    App->>API: POST /me/location
    API->>LocationSvc: Update user location
    LocationSvc->>DB: Upsert latest user location
    LocationSvc->>SuggestionSvc: Try suggest nearby station

    SuggestionSvc->>DB: Check user, FCM token and preferences
    SuggestionSvc->>DB: Check active booking and charging session
    SuggestionSvc->>DB: Find active stations with available chargers
    SuggestionSvc->>DB: Check suggestion logs

    alt Eligible and station found
        SuggestionSvc->>NotiSvc: Create nearby station notification
        NotiSvc->>DB: Save notification
        NotiSvc->>FCM: Send push notification
        FCM-->>App: Push notification
        SuggestionSvc->>DB: Save suggestion log
        App->>User: Show notification
    else Not eligible
        SuggestionSvc-->>LocationSvc: Return not sent reason
    end

    LocationSvc-->>API: Return update result
    API-->>App: Return success
```

---

## 18. Checklist triển khai backend

### Database

- [ ] Tạo bảng `user_locations`
- [ ] Tạo bảng `station_suggestion_logs`
- [ ] Bổ sung enum/type `NEARBY_AVAILABLE_STATION` cho notification
- [ ] Bổ sung preference nhận gợi ý nếu cần
- [ ] Tạo index cho `user_locations.user_id`
- [ ] Tạo index cho `station_suggestion_logs.user_id`
- [ ] Tạo index cho `station_suggestion_logs.station_id`
- [ ] Tạo index cho `station_suggestion_logs.sent_at`

### API

- [ ] Tạo DTO `UpdateUserLocationRequest`
- [ ] Tạo endpoint `POST /api/v1/me/location`
- [ ] Validate tọa độ và accuracy
- [ ] Lấy userId từ JWT
- [ ] Trả về `suggestionSent` và `reason`

### Service

- [ ] Tạo `UserLocationService`
- [ ] Tạo `StationSuggestionService`
- [ ] Tích hợp `NotificationService`
- [ ] Viết hàm tính khoảng cách Haversine
- [ ] Viết hàm tìm trạm gần nhất có trụ `AVAILABLE`
- [ ] Viết hàm kiểm tra session/booking active
- [ ] Viết hàm chống spam notification

### Notification

- [ ] Tạo notification record
- [ ] Gửi FCM đến tất cả thiết bị user
- [ ] Gửi data payload có `stationId`
- [ ] Cập nhật trạng thái gửi
- [ ] Lưu log gợi ý

### Testing

- [ ] Test user chưa có FCM token
- [ ] Test user đang có session active
- [ ] Test user đang có booking active
- [ ] Test không có trạm gần
- [ ] Test có trạm gần nhưng không có trụ available
- [ ] Test gửi notification thành công
- [ ] Test chống gửi lặp trong 15 phút
- [ ] Test không gửi lại cùng trạm trong 60 phút
- [ ] Test click notification mở đúng chi tiết trạm

---

## 19. Gợi ý triển khai theo giai đoạn

### Giai đoạn 1: MVP

- Mobile gửi vị trí khi mở app.
- Backend tìm trạm gần nhất có trụ `AVAILABLE`.
- Gửi notification nếu thỏa điều kiện.
- Chống spam cơ bản theo user trong 15 phút.

### Giai đoạn 2: Tối ưu nghiệp vụ

- Thêm preference bật/tắt nhóm notification.
- Không gửi lại cùng trạm trong 60 phút.
- Gợi ý theo nhiều tiêu chí: khoảng cách, số trụ trống, công suất, giá điện.
- Ghi nhận trạng thái `OPENED` khi user bấm notification.

### Giai đoạn 3: Nâng cao

- Theo dõi vị trí foreground khi người dùng di chuyển.
- Background location nếu cần.
- Gợi ý theo hành trình, dung lượng pin và mẫu xe.
- Dự đoán trạm sạc có khả năng còn trống khi người dùng đến nơi.
