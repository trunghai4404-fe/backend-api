# Hướng dẫn Giao tiếp MQTT giữa Backend và ESP32

Tài liệu này giải thích chi tiết về luồng hoạt động giao tiếp MQTT trong hệ thống hiện tại, file nào đóng vai trò gì, cũng như các mẫu tin nhắn (JSON Payload) để kiểm thử hoặc lập trình cho ESP32.

## 1. Cơ chế hoạt động tổng quan

Hệ thống Backend đóng cả 2 vai trò là **Subscriber (Lắng nghe sự kiện từ ESP32 báo lên)** và **Publisher (Gửi lệnh điều khiển xuống ESP32)**.

- **`MqttWorker.cs` (Background Service)**: File này như một quá trình nền chạy liên tục khi Server khởi động. Nó sẽ subscribe vào 3 topic (wildcard `+` đại diện cho mã trạm sạc `chargerCode`):
  - `chargers/+/heartbeat`
  - `chargers/+/telemetry`
  - `chargers/+/commands/ack`
- **`MqttMessageDispatcher.cs`**: Khi `MqttWorker` nhận được 1 tin nhắn, nó đẩy nội dung sang đây. File này làm nhiệm vụ "Bộ định tuyến" (Router). Nó cắt chuỗi topic ra để lấy `chargerCode` và phân loại xem tin nhắn đó thuộc loại nào (Heartbeat, Telemetry hay Ack) rồi Parse JSON thành các object (DTO) nằm trong thư mục `MqttMessages.cs` và gọi tới các "Handler" tương ứng nằm ở `Backend.Application\Mqtt\Handlers\`.

---

## 2. Các sự kiện Backend nhận từ ESP32 (Subscribing)

### A. Ping Heartbeat (Nhịp tim trạm sạc)

- **Mục đích:** Để báo cho Backend biết trạm sạc vẫn đang kết nối mạng. Nếu thời gian này không được cập nhật một lúc lâu thì Backend sẽ coi trạm đó là đang Offline.
- **File xử lý:** `HeartbeatHandler.cs`
- **Topic nhận:** `chargers/{chargerCode}/heartbeat`
- **Hoạt động:** 
  1. Cập nhật mốc thời gian `last_seen_at` bằng với thời gian gửi để đánh dấu hoạt động.
  2. Bắt giá trị `status` (nếu có) trong payload:
     - Nếu `OFFLINE` (thường do Last Will): Chuyển trạng thái trạm thành `OFFLINE`.
     - Nếu `ONLINE` (vừa khởi động lại): Kiểm tra xem có phiên sạc đang chạy (`RUNNING`/`PAUSED`) không -> gán `OCCUPIED`. Nếu có người đặt chỗ -> gán `RESERVED`. Nếu trống -> gán `AVAILABLE`.
  3. **Cơ chế phụ (Dự phòng):** Hệ thống có 1 background worker là `ChargerOfflineWorker.cs` luôn chạy ngầm để quét những thiết bị không gửi Heartbeat quá 5 phút và tự động gán chúng về `OFFLINE`.

### B. Telemetry (Nhận thông số gửi liên tục)

- **Mục đích:** Cập nhật thông số kỹ thuật liên tục (Điện áp, Dòng điện, Công suất, Điện năng tiêu thụ, Nhiệt độ...) trong một phiên sạc. Tính toán chi phí tăng dần theo từng nhịp và cập nhật tổng điện năng `EnergyKwh` mà xe đã sạc.
- **File xử lý:** `TelemetryHandler.cs`
- **Topic nhận:** `chargers/{chargerCode}/telemetry`
- **Hoạt động:**
  1. Ghi lại 1 log thống kê vào bảng `charging_telemetries`.
  2. Bắt lấy giá trị `EnergyWhTotal` (Watt-giờ tổng ESP32 gửi lên) trừ đi lượng `LastEnergyWhTotal` cũ (ở lần gửi trước đó của session) để tính khoảng chênh lệch tiêu thụ.
  3. Cộng dồn số tiền phí sạc vào trong `Session` tùy theo đơn giá KWh của trạm (`PricePerKwh`).
  4. Cập nhật lại trạng thái nếu có sự thay đổi từ phần cứng, ví dụ `State` là `RUNNING` hoặc `PAUSED` (dành cho trường hợp có nút bấm vật lý trên cây sạc ESP32).

### C. Command Ack (Xác nhận ESP32 đã thực hiện lệnh)

- **Mục đích:** Đảm bảo hệ thống điều khiển hoạt động chính xác. Khi Backend gửi lệnh `START`, `STOP`, `PAUSE`, `RESUME` xuống, lệnh này được lưu ở trạng thái chờ (`QUEUED`). Chỉ khi ESP32 thực hiện thành công và phản hồi lại 1 tin Ack, Backend mới cập nhật giao diện và tiến hành chuyển pha cho phiên sạc.
- **File xử lý:** `AckHandler.cs` (gọi đến `CommandService.AckAsync`)
- **Topic nhận:** `chargers/{chargerCode}/commands/ack`
- **Hoạt động:** Kiểm tra trạng thái báo về `success` là `true` hay `false` từ ESP32:
  - Nếu `true`: Cập nhật `Status` lệnh thành `ACKED`. Nếu lệnh là `START`, đổi trạng thái session thành `RUNNING`. Nếu lệnh là `STOP`, dừng session đổi sang `STOPPED` và thanh toán hóa đơn tự động (tạo record trong bảng `invoices`).
  - Nếu `false`: Cập nhật lệnh là `FAILED`, dừng phiên sạc và chuyển state session thành `FAILED`.

---

## 3. Lệnh Backend gửi xuống ESP32 (Publishing)

- **Mục đích:** Phục vụ chức năng khi người dùng ấn nút Start/Stop/Pause/Resume trên Web/App và gửi request đến API Endpoint.
- **File xử lý:** API Controller gọi tới `CommandService.cs`, đoạn cuối hàm `QueueAsync` gọi đến `_mqttPublisher.PublishAsync`.
- **Topic gửi đi:** `chargers/{chargerCode}/commands` (Ví dụ trên MQTT Explorer hoặc ESP32 bạn cần subscribe topic: `chargers/CHG-01/commands`)

_Lưu ý: Nếu bạn gọi lệnh từ Swagger mà không thấy bản tin trên ESP32/Client test, hãy kiểm tra xem ESP32 đã Subscribe đúng vào topic `chargers/+/commands` hay chưa._

---

## 4. Các mẫu tin nhắn JSON (Payload Sample) để kiểm thử

### ESP32 cần subscribe vào (lắng nghe):

`chargers/{chargerCode}/commands`

**Tin nhắn từ Backend gửi xuống ESP32 có định dạng như sau:**

```json
{
  "commandId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "START",
  "sessionId": "1e5b1234-a123-4b56-7890-abcdef123456"
}
```

_(Trong đó `type` có thể là: `START`, `PAUSE`, `RESUME`, `STOP`)_

---

### ESP32 cần Publish đi (gửi lên server) 3 loại tin nhắn sau:

#### 1. Sự kiện Heartbeat

- **Topic:** `chargers/{chargerCode}/heartbeat`
- **Payload mẫu:**

```json
{
  "ts": "2026-03-02T15:00:00Z"
}
```

_(Trường `ts` có thể để trống hoặc gửi `{}` nếu muốn sử dụng luôn thời gian thực của Server)_

#### 2. Sự kiện Telemetry (Gửi định kỳ liên tục trong lúc sạc)

- **Topic:** `chargers/{chargerCode}/telemetry`
- **Payload mẫu:**

```json
{
  "sessionId": "1e5b1234-a123-4b56-7890-abcdef123456",
  "ts": "2026-03-02T15:05:00Z",
  "voltage": 220.5,
  "current": 16.2,
  "powerW": 3572.1,
  "energyWhTotal": 1500.5,
  "temperatureC": 45.2,
  "state": "RUNNING"
}
```

_(Bắt buộc phải có `sessionId` và `energyWhTotal` định dạng số để server cập nhật số Watt điện tiêu thụ và chi phí sạc chính xác. Backend tính chi phí dựa trên lượng hao hụt của `energyWhTotal` giữa 2 lần gửi liên tiếp)._

#### 3. Sự kiện Command Ack (Phản hồi sau khi nhận được lệnh điều khiển)

- **Topic:** `chargers/{chargerCode}/commands/ack`
- **Payload mẫu:**

```json
{
  "commandId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "success": true,
  "response": "Started charging successfully",
  "errorMessage": null
}
```

_(Trong đó `commandId` phải **chính xác giống** với `commandId` mà Backend đã phát lệnh xuống ở trên. Nếu `success: false` thì nên đưa lý do lỗi vào `errorMessage` để Backend ghi log lại)._
