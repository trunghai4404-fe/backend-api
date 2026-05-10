# Giao tiếp ESP32 với Hệ thống Backend qua MQTT

Tài liệu này mô tả chi tiết cách thức hoạt động, luồng dữ liệu (Data Flow) và cách cấu hình để thiết bị ESP32 giao tiếp với hệ thống Backend thông qua mạng MQTT (Message Queuing Telemetry Transport).

## 1. Kiến trúc chung (Architecture)

```mermaid
sequenceDiagram
    participant ESP32 as ESP32 (Smart Charger)
    participant Broker as MQTT Broker (Mosquitto)
    participant Backend as Backend (.NET Core Worker)
    participant DB as PostgreSQL Database

    ESP32->>Broker: Maintain Connection (TCP/TLS)
    Backend->>Broker: Subscribe tới các topics (MqttWorker)

    Note over ESP32, DB: 1. Luồng Heartbeat (Keep-alive)
    loop Mỗi chu kỳ (vd: 30s)
        ESP32-)Broker: Publish `chargers/{chargerCode}/heartbeat`
        Broker-)Backend: Push message
        Backend->>DB: Cập nhật `LastSeenAt`
    end

    Note over ESP32, DB: 2. Luồng Sạc & Telemetry
    loop Mỗi 3 giây (Khi đang sạc)
        ESP32-)Broker: Publish `chargers/{chargerCode}/telemetry`
        Broker-)Backend: Push message
        Backend->>DB: Lưu chỉ số điện, tính phí, cộng dồn
    end

    Note over ESP32, DB: 3. Luồng Điều khiển (Command & ACK)
    Backend-)Broker: Publish lệnh (START/STOP) tới `chargers/{chargerCode}/commands`
    Broker-)ESP32: Push lệnh
    ESP32-->>ESP32: Thực thi lệnh (mở/đóng relay)
    ESP32-)Broker: Publish trạng thái trả về `chargers/{chargerCode}/commands/ack`
    Broker-)Backend: Push thông điệp ACK
    Backend->>DB: Đổi CommandStatus = ACKED, chuyển trạng thái Session (tạo Invoice nếu STOP)
```

## 2. Thông số kết nối (Connection Params)

Để ESP32 kết nối được với hệ thống, nó cần những thông số sau (sử dụng thư viện như `PubSubClient` bằng C++):

- **Host Broker**: IP hoặc Domain của Mosquitto broker (VD: `10.0.0.x` hoặc `mqtt.domain.com`)
- **Port**: `1883` (TCP không mã hóa) hoặc `8883` (MQTTS - mã hóa SSL/TLS)
- **Client ID**: Bắt buộc phải duy nhất. Thông thường lấy luôn địa chỉ MAC hoặc mã Code của trụ sạc. (VD: `CHG_001_12AB34CD`)
- **Username / Password**: (Nếu Broker yêu cầu xác thực - Khuyến nghị bật trên production).

## 3. Hệ thống Topics (Topic Architecture)

Backend hiện tại được cấu hình giám sát các topics thuộc chuẩn `chargers/+/...` sử dụng biểu thức chính quy (wildcard) của MQTT.

Giả sử trụ sạc có mã hệ thống đánh dấu là: `CHG_001`.

### 3.1. Topic 1: Heartbeat (ESP32 -> Backend)

- **Topic**: `chargers/CHG_001/heartbeat`
- **Direction**: ESP32 `Publish`
- **Mục đích**: Thông báo với server rằng trụ sạc vẫn đang trong trạng thái lên mạng (online) bình thường.
- **Payload (JSON)**:
  ```json
  {
    "ts": "2026-02-27T14:30:00Z"
  }
  ```
- **Xử lý phía hệ thống**: `HeartbeatHandler` trong C# sẽ bắt chuỗi này, lấy `chargerCode` ở topic, tra trong cơ sở dữ liệu và tự động cập nhật mốc thời gian `last_seen_at`.

### 3.2. Topic 2: Telemetry (Dòng điện, Công suất) (ESP32 -> Backend)

- **Topic**: `chargers/CHG_001/telemetry`
- **Direction**: ESP32 `Publish`
- **Mục đích**: Gửi các chỉ số vật lý, mức tiêu hao năng lượng liên tục để Backend tính tiền và hiển thị lên App cho người dùng.
- **Payload (JSON)**:
  ```json
  {
    "sessionId": "a1b2c3d4-e5f6-7890-1234-56789abcdef0", // ID của phiên sạc hiện tại
    "ts": "2026-02-27T14:30:03Z", // Giờ thiết bị đồng bộ NTP
    "voltage": 220.5, // V (Điện áp)
    "current": 15.2, // A (Dòng điện)
    "powerW": 3351.6, // W (Công suất)
    "energyWhTotal": 5400.1, // Wh (Tổng điện năng lượng tích dồn đo được)
    "temperatureC": 45.3 // Độ C (Nhiệt độ module sạc/relay)
  }
  ```
- **Xử lý phía hệ thống**: `TelemetryHandler` xử lý delta điện năng (tính bằng cách lấy `Total` mới trừ đi `Total` chốt lần trước), sau đó chuyển Wh thành KWh hệ thập phân, sau đó nhân với `PricePerKwh` của trạm thiết lập sẵn để trích xuất ra VND (`Cost`).

### 3.3. Topic 3: Commands (Backend -> ESP32)

- **Topic**: `chargers/CHG_001/commands`
- **Direction**: ESP32 `Subscribe`
- **Mục đích**: Chờ nhận tín hiệu vận hành trụ cắm. Phía Server gửi tin khi người dùng bấm qua App.
- **Payload (JSON)**:
  ```json
  {
    "commandId": "e3b8d...a3c",
    "type": "START", // Có thể là "START", "PAUSE", "RESUME", "STOP"
    "targetAmount": 100000 // Tùy chọn: Dừng sạc khi đạt móc 100,000đ (optional)
  }
  ```
- **Xử lý phía ESP32**: Parse chuỗi JSON. Nếu thấy lệnh "START", kích mạch công suất cao (bật Relay). Sau đó ghi nhớ `commandId` để chuẩn bị phản hồi.

### 3.4. Topic 4: Command Acknowledgment (ACK) (ESP32 -> Backend)

- **Topic**: `chargers/CHG_001/commands/ack`
- **Direction**: ESP32 `Publish`
- **Mục đích**: Khẳng định với server rằng ESP32 đã tiếp thu và xử lý lệnh.
- **Payload (JSON)**:
  ```json
  {
    "commandId": "e3b8d...a3c", // ID gửi kèm lúc nhận lệnh
    "success": true,
    "response": "Relay ON", // Chuỗi mô tả tùy ý
    "errorMessage": null, // Ghi lỗi nếu success = false
    "ts": "2026-02-27T14:30:02Z"
  }
  ```
- **Xử lý phía hệ thống**: `AckHandler` map `commandId` tới bảng `ChargerCommand` để đổi cờ trạng thái `QUEUED` -> `ACKED`. Rất quan trọng: nếu lệnh gốc là `STOP` mà ESP báo thành công, Back-end sẽ đóng luôn chu trình session thành `BILLED` và tiến hành đẻ ra bản ghi `Invoice` để người tiêu dùng phải thanh toán.

## 4. Xử lý đồng bộ hóa đồng hồ (Time Synchronization)

Do ESP32 không có pin nuôi đồng hồ thời gian thực (RTC) khi mất điện, mỗi lần khởi động lại nó phải:

1. Kết nối WiFi
2. Dùng thư viện `time.h` hoặc `NTPClient` trỏ tới `pool.ntp.org` để fetch thời gian UTC thực tế.
3. Sinh timestamp kiểu ISO 8601 (VD: `"2026-02-27T14:30:00Z"`) cho property `"ts"` ở mọi JSON.

> _Lưu ý: Không dùng giờ local múi giờ GMT+7, cứ nhét thẳng biến UTC vào và gắn suffix `Z`. Phía Entity Framework ở Back-end tự biết map vào PostgreSql `timestamptz` chuẩn xác._

## 5. Xử lý ngắt kết nối (Disconnect Handling / LWT)

- Khi setup chuỗi đăng nhập ở ESP32 lên broker, dùng chức năng **Last Will and Testament (LWT)** (Di chúc).
- Set ESP32 khi login cấu hình LWT topic là `chargers/CHG_001/heartbeat`.
- Nội dung LWT nên khác một chút, vd: `{ "status": "OFFLINE" }`
- Điều này để làm gì? Nếu mạng Wifi rớt đột ngột và TCP chết, Broker MQTT sẽ tự động móc "di chúc" này và bắn ra thay ESP32. Nếu Backend đọc được tin kiện Heartbeat này kèm trạng thái offline, ta tự động đổi trạng thái thiết bị thành `OFFLINE` (trên App sẽ hiển thị đứt mạng).
- Khi thiết bị khởi động lại và kết nối thành công, nó nên gửi một bản tin Heartbeat với nội dung `{ "status": "ONLINE" }`. Lúc này, Backend sẽ tự động phục hồi trạng thái:
  - Nếu có tiến trình sạc đang chạy (`RUNNING` / `PAUSED`), trạm tự động chuyển về `OCCUPIED`.
  - Nếu có người dùng đang đặt trước (`Pending` / `Active`), trạm tự động chuyển về `RESERVED`.
  - Nếu không vướng bận gì, trạm tự chuyển về `AVAILABLE`.
- **Dự phòng (Fallback):** Trong trường hợp rớt kết nối mạng trầm trọng mà không kịp phát sinh LWT, hệ thống Backend đã tích hợp sẵn một **Background Service (`ChargerOfflineWorker`)** tự động quét định kỳ mỗi 1 phút. Bất kỳ trạm sạc nào không có tín hiệu Heartbeat (cột `LastSeenAt`) quá 5 phút sẽ tự động bị giáng xuống trạng thái `OFFLINE` để đảm bảo hệ thống luôn mô tả đúng thực tế.

## 6. Luồng Demo Code Arduino C++ Pseudo-Code cơ bản

```cpp
#include <PubSubClient.h>
#include <ArduinoJson.h>

void callback(char* topic, byte* payload, unsigned int length) {
  // Lắng nghe topic .../commands
  // 1. Phân tích commandId, type ("START" hay "STOP")
  // 2. Kích Relay vật lý
  // 3. Publish lệnh phản hồi lên .../commands/ack
  String respTopic = "chargers/CHG_001/commands/ack";
  String ackJson = "{\"commandId\":\"xxx\", \"success\":true}";
  mqttClient.publish(respTopic.c_str(), ackJson.c_str());
}

void loop() {
  if (!mqttClient.connected()) {
     reconnect();
  }
  mqttClient.loop();

  unsigned long currentMillis = millis();
  if (currentMillis - lastTelemetryMillis >= 3000) {
    lastTelemetryMillis = currentMillis;
    // Đọc cảm biến AC (PZEM-004T chẳn hạn)
    // Tính toán Voltage, Current, Power, Wh

    // Gửi dữ liệu đi
    String telemetryTopic = "chargers/CHG_001/telemetry";
    String payload = "{ \"sessionId\":\"yyy\", \"energyWhTotal\": 150.2 }";
    mqttClient.publish(telemetryTopic.c_str(), payload.c_str());
  }
}
```

Tóm lại, Backend đóng vai trò như não bộ theo dõi và ghi chép, còn ESP32 đóng vai trò như cánh tay thực thi và báo cáo hiện trạng tiêu thụ mỗi 3 giây thông minh và đáng tin cậy bằng QoS = 1 tối thiểu của cấu hình MQTT client.
