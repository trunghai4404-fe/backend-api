# Hướng dẫn tích hợp Mobile App: Gợi ý trạm sạc khả dụng gần bạn

Tài liệu này hướng dẫn lập trình viên mobile (React Native / Expo Router) tích hợp chức năng **tự động gợi ý trạm sạc trống gần người dùng** và báo cáo tương tác người dùng.

---

## 1. Luồng xử lý tổng quan

```mermaid
sequenceDiagram
    participant App as React Native App
    participant FCM as Firebase (FCM)
    participant API as Backend API

    App->>API: POST /api/v1/me/location (gửi GPS hiện tại)
    API->>API: Validate & check rules (cooldown, busy, active)
    alt Đủ điều kiện và tìm thấy trạm sạc
        API->>FCM: Gửi Push Notification (payload chứa stationId, logId)
        FCM-->>App: Nhận push notification (background/foreground)
        Note over App: Người dùng bấm vào Notification
        App->>API: POST /api/v1/me/station-suggestions/{suggestionLogId}/opened
        App->>App: Điều hướng đến màn hình chi tiết trạm sạc /station/{stationId}
    else Không đủ điều kiện sạc/cooldown/không có trạm trống
        API-->>App: Trả về success = true, suggestionSent = false
    end
```

---

## 2. Điều kiện cần có trên Mobile App

1. Thiết bị của người dùng đã đăng nhập (JWT token hợp lệ).
2. Quyền truy cập vị trí thiết bị (`Location Permission`):
   - Cần xin quyền truy cập vị trí của người dùng lúc mở app (`Foreground location`).
3. Quyền nhận thông báo đẩy (`Notification Permission`).
4. FCM Token đã được liên kết với hệ thống qua API: `POST /api/v1/users/me/devices`.

---

## 3. Các API chính cần tích hợp

### 3.1. Cập nhật vị trí hiện tại
Mobile App tự động gọi API này khi người dùng **mở app** (`APP_OPEN`), hoặc khi **vị trí thay đổi** (`LOCATION_UPDATE`).

*   **Endpoint:** `POST /api/v1/me/location`
*   **Headers:** `Authorization: Bearer <JWT_ACCESS_TOKEN>`
*   **Request Body:**
    ```json
    {
      "latitude": 10.762622,
      "longitude": 106.660172,
      "accuracy": 20,
      "source": "APP_OPEN"
    }
    ```
    *   `source` có thể truyền: `APP_OPEN`, `LOCATION_UPDATE`, hoặc `MANUAL_REFRESH`.
*   **Response (khi có gợi ý được gửi):**
    ```json
    {
      "success": true,
      "message": null,
      "data": {
        "success": true,
        "suggestionSent": true,
        "reason": null
      }
    }
    ```
*   **Response (khi không gửi gợi ý - ví dụ do cooldown hoặc vị trí không di chuyển đáng kể):**
    ```json
    {
      "success": true,
      "message": null,
      "data": {
        "success": true,
        "suggestionSent": false,
        "reason": "LOCATION_NOT_MOVED_SIGNIFICANTLY"
      }
    }
    ```
    *Các mã lý do (`reason`) có thể nhận được:*
    - `LOCATION_NOT_MOVED_SIGNIFICANTLY`: Vị trí mới cách vị trí cũ chưa tới 500m và thời gian cập nhật dưới 5 phút.
    - `SUGGESTION_DISABLED`: Chức năng gợi ý bị tắt trên toàn hệ thống.
    - `NOTIFICATION_DISABLED`: Người dùng tắt nhận gợi ý trạm sạc trong phần cài đặt.
    - `NO_FCM_TOKEN`: Tài khoản chưa đăng ký thiết bị nhận thông báo nào.
    - `HAS_ACTIVE_SESSION`: Người dùng đang sạc xe.
    - `HAS_ACTIVE_BOOKING`: Người dùng đang có lịch đặt chỗ trước.
    - `NO_AVAILABLE_STATION`: Không tìm thấy trạm sạc active còn trụ trống trong bán kính sạc (mặc định 5km).
    - `RATE_LIMITED`: Vượt quá số thông báo gợi ý tối đa trong ngày (10 lần) hoặc bị giới hạn bởi cooldown toàn cục (15 phút).
    - `SAME_STATION_RECENTLY_SENT`: Trạm sạc này vừa mới được gợi ý cho người dùng trong vòng 60 phút qua.
    - `FCM_SEND_FAILED`: Gợi ý được tạo nhưng gửi qua cổng Firebase FCM bị lỗi.

---

### 3.2. Báo cáo đã mở thông báo gợi ý trạm
Gọi API này ngay khi người dùng bấm vào notification gợi ý trạm sạc trên điện thoại để cập nhật trạng thái log gợi ý sang `OPENED` (phục vụ phân tích tỷ lệ tương tác & thống kê).

*   **Endpoint:** `POST /api/v1/me/station-suggestions/{suggestionLogId}/opened`
*   **Headers:** `Authorization: Bearer <JWT_ACCESS_TOKEN>`
*   **Response:**
    ```json
    {
      "success": true,
      "message": "Đã ghi nhận người dùng mở thông báo gợi ý trạm sạc."
    }
    ```

---

### 3.3. Cài đặt nhận thông báo (Preferences)
Người dùng có thể bật/tắt nhóm thông báo gợi ý trạm trong màn hình Cài đặt của Mobile App.

*   **Lấy cấu hình hiện tại:** `GET /api/v1/me/notification-preferences`
    *   **Response:**
        ```json
        {
          "success": true,
          "data": {
            "nearbyStationSuggestionEnabled": true,
            "promotionEnabled": true,
            "sessionEnabled": true,
            "paymentEnabled": true
          }
        }
        ```
*   **Cập nhật cấu hình:** `PUT /api/v1/me/notification-preferences`
    *   **Request Body:**
        ```json
        {
          "nearbyStationSuggestionEnabled": false,
          "promotionEnabled": true,
          "sessionEnabled": true,
          "paymentEnabled": true
        }
        ```
    *   **Response:**
        ```json
        {
          "success": true,
          "message": "Cập nhật cài đặt nhận thông báo thành công."
        }
        ```

---

## 4. Firebase Cloud Messaging (FCM) Payload & Định tuyến

Hệ thống sẽ gửi push notification với định dạng data payload chi tiết. Mobile App cần parse payload này để biết đích điều hướng.

### 4.1. Cấu trúc Payload FCM gửi xuống
```json
{
  "to": "<fcm_token>",
  "notification": {
    "title": "Có trạm sạc khả dụng gần bạn",
    "body": "Trạm sạc Quận 1 còn 3 trụ sạc trống, cách bạn khoảng 1.2 km."
  },
  "data": {
    "type": "NEARBY_AVAILABLE_STATION",
    "stationId": "b4bb4e82-6f8b-48f4-a9cf-2fd781c45609",
    "stationName": "Trạm sạc Quận 1",
    "distanceKm": "1.2",
    "availableChargers": "3",
    "targetScreen": "station/[id]",
    "suggestionLogId": "a1b2c3d4-e5f6-7a8b-9c0d-1e2f3a4b5c6d"
  }
}
```

### 4.2. Xử lý sự kiện bấm Notification trên React Native

Mobile App cần cấu hình xử lý click cho 3 trạng thái ứng dụng:

```typescript
import messaging from '@react-native-firebase/messaging';
import { useRouter } from 'expo-router';
import { useEffect } from 'react';

export function useNotificationNavigation() {
  const router = useRouter();

  const handleNotificationClick = async (remoteMessage: any) => {
    const data = remoteMessage?.data;
    if (data && data.type === 'NEARBY_AVAILABLE_STATION') {
      const { stationId, suggestionLogId } = data;

      // 1. Gửi log đã mở thông báo lên backend (không chặn luồng điều hướng)
      trackOpened(suggestionLogId);

      // 2. Điều hướng đến màn hình chi tiết trạm sạc ứng với file app/station/[id].tsx
      router.push(`/station/${stationId}`);
    }
  };

  const trackOpened = async (logId: string) => {
    try {
      await fetch(`https://api.yourdomain.com/api/v1/me/station-suggestions/${logId}/opened`, {
        method: 'POST',
        headers: {
          'Authorization': `Bearer ${await getUserToken()}`,
          'Content-Type': 'application/json'
        }
      });
    } catch (error) {
      console.warn("Failed to track suggestion opened log:", error);
    }
  };

  useEffect(() => {
    // A. Ứng dụng đang chạy ở chế độ nền (Background State)
    const unsubscribe = messaging().onNotificationOpenedApp((remoteMessage) => {
      handleNotificationClick(remoteMessage);
    });

    // B. Ứng dụng đã bị đóng hoàn toàn (Killed State / Cold Start)
    messaging()
      .getInitialNotification()
      .then((remoteMessage) => {
        if (remoteMessage) {
          handleNotificationClick(remoteMessage);
        }
      });

    return unsubscribe;
  }, []);
}
```

---

## 5. Xử lý khi ứng dụng ở Foreground (Đang mở)

Khi người dùng đang mở app, để tránh làm gián đoạn trải nghiệm bằng cách bật màn hình khẩn cấp, mobile app có thể:
1. Hiển thị một biểu ngữ thông báo nhỏ (custom banner) ở cạnh trên màn hình.
2. Hoặc hiển thị Toast Notification cho phép người dùng click để dẫn tới màn hình trạm.

Ví dụ sử dụng thư viện thông báo cục bộ hoặc Custom Banner Component:

```typescript
useEffect(() => {
  const unsubscribe = messaging().onMessage(async (remoteMessage) => {
    // Ứng dụng đang mở (Foreground)
    const data = remoteMessage?.data;
    if (data && data.type === 'NEARBY_AVAILABLE_STATION') {
      // Hiển thị custom banner trong app của bạn
      showCustomBanner({
        title: remoteMessage.notification?.title || "Gợi ý trạm sạc",
        body: remoteMessage.notification?.body || "",
        onPress: () => handleNotificationClick(remoteMessage)
      });
    }
  });

  return unsubscribe;
}, []);
```
