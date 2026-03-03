# Kiến trúc Giao tiếp MQTT giữa Backend và ESP32

Tài liệu này mô tả các thành phần (files) liên quan đến giao thức MQTT đã được tạo ra ở Backend và cách chúng hoạt động cùng nhau để giao tiếp với trạm sạc ESP32.

## 1. Các file đã thiết lập và chức năng

### 1.1. Hạ tầng lắng nghe và gửi tin nhắn (Infrastructure)

Những file này đóng vai trò kết nối trực tiếp với MQTT Broker:

- **`Backend.Infrastructure/Messaging/Mqtt/MqttWorker.cs`**
  - **Vai trò:** Là một Background Service (chạy ngầm liên tục) chịu trách nhiệm kết nối đến MQTT Broker, cấu hình tùy chọn quản lý kết nối (tự động reconnect), và `Subscribe` các topic từ ESP32 gửi lên.
  - **Topic đăng ký:** Lắng nghe tất cả các trạm qua wildcard `+` ví dụ: `{Prefix}/+/heartbeat`, `{Prefix}/+/telemetry`, `{Prefix}/+/commands/ack`.
  - **Hoạt động:** Khi có bất kỳ tin nhắn nào gởi đến các topic này, nó sẽ đọc `Payload`, tạo ra một Thread (Scope) mới và gọi đến `IMqttMessageDispatcher` để phân luồng xử lý.
- **`Backend.Infrastructure/Messaging/Mqtt/MqttPublisher.cs` (và `IMqttPublisher`)**
  - **Vai trò:** Là một service cung cấp hàm `PublishAsync`.
  - **Hoạt động:** Nhận đầu vào là `topic` và `payload`, sử dụng MQTT Client để đẩy (enqueue) thông điệp lên Broker. Backend sử dụng service này để gửi lệch (commands) trực tiếp xuống các trạm sạc ESP32.
- **`Backend.Infrastructure/Messaging/Mqtt/MqttOptions.cs`**
  - File cấu hình ánh xạ từ `appsettings.json`, chứa các thông tin như `Host`, `Port`, `ClientId`, và `TopicPrefix`.

### 1.2. Phân luồng tin nhắn (Dispatcher)

- **`Backend.Application/Mqtt/MqttMessageDispatcher.cs` (và `IMqttMessageDispatcher`)**
  - **Vai trò:** Làm nhiệm vụ định tuyến (Router).
  - **Hoạt động:** Phân tích `Topic` nhận được từ `MqttWorker` để lấy ra mã trạm sạc (`chargerCode`). Dựa vào phần đuôi của topic (vd: `.../heartbeat`, `.../telemetry`, `.../commands/ack`), dispatcher sẽ tự động Deserialize payload từ JSON sang các đối tượng DTO tương ứng và gọi đến các `Handler` cụ thể để xử lý nghiệp vụ.

### 1.3. Các bộ xử lý nghiệp vụ (Handlers)

Đây là phần cốt lõi xử lý Dữ liệu IoT đẩy lên Backend:

- **`HeartbeatHandler.cs` (`Backend.Application/Mqtt/Handlers`)**
  - **Mục đích:** Xử lý gói tin "nhịp tim".
  - **Logic:** Cập nhật lại thời gian `LastSeenAt` của trạm sạc trong cơ sở dữ liệu. Nhờ đó, Backend biết được trạm sạc nào đang Online hay Offline.
- **`TelemetryHandler.cs` (`Backend.Application/Mqtt/Handlers`)**
  - **Mục đích:** Xử lý các thông số đo lường liên tục (Dòng, Áp, Công suất, Nhiệt độ, Năng lượng tiêu thụ, ...).
  - **Logic:**
    1.  Kiểm tra Charger và Charging Session (Phiên sạc) có hợp lệ không.
    2.  Lưu bản ghi Telemetry vào database (`ChargingTelemetry`).
    3.  Cập nhật số năng lượng đã sạc (`EnergyKwh`) và tính toán tiền sạc (`Cost`) dự kiến.
    4.  Gửi thông báo Realtime qua WebSocket/SignalR (bằng `IRealtimeNotifier`) đến giao diện người dùng (Mobile App/Web) để dashboard của khách hàng cập nhật ngay lập tức.
- **`AckHandler.cs` (`Backend.Application/Mqtt/Handlers`)**
  - **Mục đích:** Xử lý gói tin phản hồi (Acknowledge) khi Backend gửi một lệnh nào đó xuống trạm sạc.
  - **Logic:** Cập nhật trạng thái của lệnh (`CommandService.AckAsync`) trong database, xác nhận cho người dùng biết lệnh (vd: Bắt đầu sạc, Dừng sạc) có được trạm sạc thực thi thủ thành công hay gặp lỗi.

### 1.4. Đối tượng Dữ liệu (DTOs)

- **Thư mục `Backend.Application/DTOs/Mqtt/`**
  - Chứa các cấu trúc class map với JSON từ ESP32 gửi lên (vd `HeartbeatMsg`, `TelemetryMsg`, `AckMsg`).

---

## 2. Luồng hoạt động (Data Flow)

### Kịch bản 1: ESP32 gửi dữ liệu hoạt động lên Backend (Telemetry)

1. **ESP32:** Liên tục đọc trạng thái từ phần cứng và Gửi tín hiệu Publish kèm JSON Payload lên topic `chargers/CHARGER_001/telemetry`.
2. **MqttWorker:** Nhận được thông điệp từ Broker, chuyển `Topic` và `Payload` thô qua cho `MqttMessageDispatcher`.
3. **Dispatcher:** Thấy topic kết thúc bằng chữ `telemetry`. Tiến hành cắt chuỗi chuỗi lấy được biến `CHARGER_001`. Chuyển đổi JSON thành đối tượng `TelemetryMsg`. Gọi đến `ITelemetryHandler.HandleAsync`.
4. **TelemetryHandler:** Thao tác với Database (Cập nhật điện năng cho Session hiện tại) và gọi `RealtimeNotifier` để thông báo cho Client đang mở App xem quá trình sạc trực tiếp.

### Kịch bản 2: Backend điều khiển ESP32 (Phát lệnh sạc / Dừng sạc)

1. **User (Mobile/Web):** Bấm nút "Bắt đầu sạc" gọi 1 REST API trên Backend.
2. **CommandService:** Tạo một record Command trong Database (trạng thái chờ). Sau đó sử dụng hàm `IMqttPublisher.PublishAsync()` gửi JSON lệnh tới topic như `chargers/CHARGER_001/commands/start`.
3. **ESP32:** Nhận được yêu cầu từ topic đã Subcribe, tiến hành đóng Relay cấp dòng rò.
4. **ESP32:** Sau khi bật thành công, Publish lại chuỗi JSON xác nhận thành công về topic: `chargers/CHARGER_001/commands/ack` (Kèm theo Id lệnh vừa nhận).
5. **Worker -> Dispatcher -> AckHandler:** Backend nhận được bản tin xác nhận, dựa theo Id đó chuyển trạng thái Command trong DB thành "Thành công", API chờ ở bước 1 có thể trả về thông báo Thành công cho Users.

Với kiến trúc này, chúng ta tách biệt hoàn toàn tầng lắng nghe, nhận diện gói tin (Infra/Dispatcher) và phần điều phối nghiệp vụ (Handlers), giúp dễ mở rộng khi thêm các loại Topic hoặc cảm biến khác từ ESP32.
