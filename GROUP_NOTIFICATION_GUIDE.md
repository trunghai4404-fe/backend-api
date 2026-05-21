# Hướng dẫn sử dụng Notification cho Nhóm User

## Tổng quan

Hệ thống thông báo đã được nâng cấp để hỗ trợ gửi thông báo đến **một nhóm user** thay vì chỉ gửi cho một user riêng lẻ hoặc broadcast cho tất cả.

## Các trường hợp sử dụng

### 1. Gửi cho một nhóm user (NEW)
```json
{
  "title": "Thanh toán thành công",
  "body": "Thanh toán của bạn đã được xử lý",
  "type": "PAYMENT",
  "data": "{\"invoiceId\": \"123\"}",
  "userIds": [
    "550e8400-e29b-41d4-a716-446655440000",
    "550e8400-e29b-41d4-a716-446655440001",
    "550e8400-e29b-41d4-a716-446655440002"
  ]
}
```

**Khi sử dụng:**
- Gửi thông báo cho một nhóm user cụ thể (vd: các station admin, hay những user đã đặt chỗ cho một chuyến)
- Hệ thống tự động loại bỏ các UserIds trùng lặp
- Gửi ngay lập tức nếu không có `ScheduledAt`

### 2. Gửi cho một user riêng lẻ
```json
{
  "title": "Thông báo từ hệ thống",
  "body": "Chỗ sạc của bạn sẽ sắp hết",
  "type": "SYSTEM",
  "userId": "550e8400-e29b-41d4-a716-446655440000"
}
```

### 3. Broadcast cho tất cả user
```json
{
  "title": "Bảo trì hệ thống",
  "body": "Hệ thống sẽ bảo trì từ 2-3 AM",
  "type": "SYSTEM"
}
```

### 4. Lên lịch gửi (cho nhóm hoặc tất cả)
```json
{
  "title": "Nhắc nhở thanh toán",
  "body": "Thanh toán của bạn sắp hết hạn",
  "type": "PAYMENT",
  "userIds": [
    "550e8400-e29b-41d4-a716-446655440000",
    "550e8400-e29b-41d4-a716-446655440001"
  ],
  "scheduledAt": "2026-05-22T10:00:00Z"
}
```

## API Endpoint

### POST `/api/v1/admin/notifications`

#### Request Body

```typescript
interface CreateNotificationDto {
  title: string;                  // Bắt buộc
  body: string;                   // Bắt buộc
  type?: NotificationType;        // SYSTEM, PAYMENT, BOOKING, etc. (default: SYSTEM)
  data?: string;                  // JSON string chứa dữ liệu thêm
  
  // Một trong ba tùy chọn:
  userId?: string;                // Gửi cho một user
  userIds?: string[];             // Gửi cho nhóm user (PRIORITY 1)
  // Nếu cả hai đều trống -> Broadcast cho tất cả
  
  scheduledAt?: string;           // ISO 8601 datetime (vd: 2026-05-22T10:00:00Z)
}
```

#### Response

```typescript
{
  "success": true,
  "data": "Đã gửi thông báo cho 3 người dùng.",
  "message": null
}
```

## Luồng xử lý (Flow)

### Ưu tiên (Priority)
1. **UserIds (nhóm)** - Nếu có UserIds, sẽ ưu tiên
2. **UserId (riêng lẻ)** - Nếu chỉ có UserId
3. **Broadcast (tất cả)** - Nếu cả hai đều null

### Từng bước

1. **Validation**
   - Kiểm tra Title & Body bắt buộc
   - Nếu UserIds có giá trị, loại bỏ duplicates

2. **Lưu vào Database**
   - Tạo một record Notification cho **mỗi user trong nhóm**
   - Set `IsSent = false` nếu `ScheduledAt` ở tương lai
   - Set `IsSent = true` và `SentAt = now` nếu gửi ngay

3. **Gửi Push Notification**
   - Lấy FCM tokens của tất cả user trong nhóm
   - Chia thành batch 500 tokens (giới hạn Firebase)
   - Gọi Firebase API để gửi

4. **Response**
   - Trả về số lượng user nhận được thông báo
   - Nếu scheduled: "Đã lên lịch gửi thông báo cho 5 người dùng."
   - Nếu gửi ngay: "Đã gửi thông báo cho 5 người dùng."

## Ví dụ thực tế

### Gửi thông báo khi hoàn thành lệnh sạc

```csharp
// Khi user hoàn thành lệnh sạc, gửi thông báo cho user đó
await _notificationService.AdminSendNotificationAsync(new CreateNotificationDto
{
    Title = "Lệnh sạc hoàn thành",
    Body = "Lệnh sạc của bạn đã hoàn thành",
    Type = NotificationType.SYSTEM,
    UserId = userId,
    Data = JsonSerializer.Serialize(new { chargingSessionId = sessionId })
}, ct);
```

### Gửi thông báo cho tất cả user sắp hết hạn thanh toán

```csharp
// Lấy danh sách user sắp hết hạn
var expiredUserIds = await GetUsersWithExpiredPaymentAsync();

await _notificationService.AdminSendNotificationAsync(new CreateNotificationDto
{
    Title = "Nhắc nhở thanh toán",
    Body = "Thanh toán của bạn sắp hết hạn",
    Type = NotificationType.PAYMENT,
    UserIds = expiredUserIds.ToArray(),
    Data = JsonSerializer.Serialize(new { daysLeft = 3 })
}, ct);
```

### Gửi thông báo bảo trì hệ thống vào giờ cụ thể

```csharp
await _notificationService.AdminSendNotificationAsync(new CreateNotificationDto
{
    Title = "Bảo trì hệ thống",
    Body = "Hệ thống sẽ bảo trì từ 2-3 AM, vui lòng sắp xếp lại",
    Type = NotificationType.SYSTEM,
    ScheduledAt = DateTimeOffset.UtcNow.AddHours(24) // Gửi sau 24 giờ
}, ct);
```

## Lợi ích

✅ **Linh hoạt**: Có thể gửi cho 1 user, nhóm users, hoặc tất cả  
✅ **Hiệu quả**: Batch processing giảm số lần gọi API  
✅ **Lên lịch**: Hỗ trợ scheduled notifications  
✅ **Dễ mở rộng**: Có thể thêm filter (role-based, status-based, etc.)  

## Ghi chú

- Mỗi user trong nhóm sẽ có một record Notification riêng trong DB
- Push notifications được gửi theo batch 500 tokens
- Các token trùng lặp sẽ bị loại bỏ trước gửi
- Scheduled notifications được xử lý bởi background job `ProcessScheduledNotificationsAsync()`
