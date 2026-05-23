# Báo Cáo Phân Tích & Luồng Hoạt Động Chức Năng Sạc Theo Số Tiền Mục Tiêu (Target Amount)

Tài liệu này được biên soạn để phục vụ làm báo cáo đồ án / báo cáo kỹ thuật. Tài liệu mô tả chi tiết cơ chế kiểm soát, công thức cập nhật chi phí thời gian thực và biểu đồ luồng hoạt động (**Sequence Diagram**) của chức năng **Sạc giới hạn theo số tiền mục tiêu (Target Amount)**.

---

## 1. Tổng Quan Nghiệp Vụ

Chức năng **Sạc theo số tiền mục tiêu** cho phép người dùng thiết lập trước một hạn mức số tiền mong muốn (ví dụ: sạc đúng 100,000 VND hoặc 200,000 VND rồi tự động ngắt). Điều này giúp người dùng chủ động kiểm soát chi phí sạc mà không cần phải đứng canh tại trụ sạc để bấm dừng thủ công.

---

## 2. Các Ràng Buộc & Kiểm Tra Điều Kiện (Validation Guards)

Khi người dùng thực hiện tạo phiên sạc (`POST /api/v1/charging-sessions`):

1.  **Hạn mức tối thiểu**: Hạn mức `TargetAmount` nếu được thiết lập bắt buộc phải **từ 100,000 VND trở lên**.
    ```text
    targetAmount >= 100000
    ```
2.  **Đảm bảo khả năng thanh toán**: Hệ thống truy vấn số dư ví nội bộ của người dùng (`wallet.Balance`) để đảm bảo số dư khả dụng lớn hơn hoặc bằng số tiền mục tiêu đã thiết lập.
    ```text
    wallet.Balance >= targetAmount
    ```
    *Nếu một trong hai điều kiện trên không thoả mãn, hệ thống sẽ ném lỗi và từ chối tạo phiên sạc.*

---

## 3. Cơ Chế Tính Chi Phí Thời Gian Thực & Tự Động Ngắt Sạc

Trong quá trình sạc, trụ sạc (thiết bị IoT) liên tục gửi các bản tin đo đạc năng lượng tiêu thụ (`EnergyWhTotal`) lên Backend qua giao thức MQTT.

1.  **Cập nhật điện năng tiêu thụ và chi phí**: Khi nhận bản tin telemetry sạc, Backend tính lượng điện tăng thêm (`deltaKwh`) và cộng dồn vào phiên sạc:
    ```text
    deltaKwh = (msg.EnergyWhTotal - session.LastEnergyWhTotal) / 1000
    session.EnergyKwh += deltaKwh
    session.Cost += deltaKwh * pricePerKwh
    ```
2.  **Kiểm tra điều kiện ngắt sạc (Auto-Stop Trigger)**: Tại mỗi chu kỳ nhận dữ liệu đo đạc (Telemetry), hệ thống kiểm tra điều kiện:
    ```text
    session.Cost >= session.TargetAmount
    ```
3.  **Thực thi dừng sạc**: Nếu chi phí tích lũy đạt hoặc vượt quá hạn mức mục tiêu, Backend lập tức gửi lệnh dừng sạc xuống thiết bị:
    *   Gọi `CommandService.QueueAsync(session.Id, CommandType.STOP)` để tạo và gửi lệnh dừng sạc qua kênh truyền MQTT/OCPP tới trụ sạc.
4.  **Hoàn tất phiên sạc**: Khi trụ sạc nhận lệnh và dừng thành công, nó gửi phản hồi trạng thái `STOPPED`. Backend chuyển trạng thái phiên sạc sang `STOPPED` / `BILLED`, cập nhật lý do dừng phiên sạc là **`TARGET_AMOUNT_REACHED`**, và tạo hóa đơn Invoice cuối cùng.

---

## 4. Biểu Đồ Luồng Hoạt Động (Sequence Diagram)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng
    participant App as Mobile App
    participant SessionSvc as Session Service (Backend)
    participant TelemetryHdl as Telemetry Handler (Backend)
    participant CommandSvc as Command Service (Backend)
    participant Db as Database (Postgres)
    participant Charger as Trụ Sạc (Hardware)

    User->>App: Chọn trụ sạc, nhập Số tiền mục tiêu (Ví dụ: 150k)
    App->>SessionSvc: POST /api/v1/charging-sessions (chargerId, targetAmount = 150000)
    
    SessionSvc->>Db: Lấy thông tin Ví & Kiểm tra số dư Balance
    Db-->>SessionSvc: Ví của User (Balance)
    
    alt Số dư ví < 150,000 VND
        SessionSvc-->>App: Trả về lỗi "Số dư ví không đủ chi trả số tiền mục tiêu"
    else Số dư ví >= 150,000 VND
        SessionSvc->>Db: Lưu phiên sạc mới (State: CREATED, target_amount = 150000)
        Db-->>SessionSvc: Lưu thành công
        SessionSvc-->>App: Trả về thông tin Session
    end

    User->>App: Bấm "Bắt đầu sạc (Start)"
    App->>SessionSvc: POST /api/v1/charging-sessions/{id}/start
    SessionSvc->>Charger: Gửi lệnh START (kèm tham số targetAmount) qua MQTT
    Charger-->>SessionSvc: Xác nhận ACK lệnh START
    SessionSvc->>Db: Cập nhật Session State = RUNNING
    Db-->>SessionSvc: Lưu thành công
    SessionSvc-->>App: Trạng thái: Đang sạc...

    loop Chu kỳ gửi dữ liệu đo đạc (Telemetry) mỗi 10-30 giây
        Charger->>TelemetryHdl: Gửi dữ liệu sạc (EnergyWhTotal, Voltage, Current, PowerW)
        TelemetryHdl->>Db: Lấy thông tin Session đang chạy
        Db-->>TelemetryHdl: Session data (TargetAmount = 150000)
        
        TelemetryHdl->>TelemetryHdl: 1. Tính deltaKwh tiêu hao thêm<br/>2. Cộng dồn session.EnergyKwh và session.Cost
        TelemetryHdl->>Db: Ghi lịch sử telemetry & Cập nhật session.Cost hiện tại
        Db-->>TelemetryHdl: Lưu thành công
        
        alt session.Cost >= session.TargetAmount (Ví dụ: Chi phí sạc đạt 150,005 VND)
            TelemetryHdl->>CommandSvc: Yêu cầu dừng sạc khẩn cấp
            CommandSvc->>Charger: Gửi lệnh STOP qua MQTT xuống trụ sạc
            Charger-->>CommandSvc: Xác nhận nhận lệnh STOP & ngắt dòng điện thực tế
            Charger->>TelemetryHdl: Báo cáo trạng thái mới (State = STOPPED)
            TelemetryHdl->>TelemetryHdl: Gọi xử lý kết thúc sạc (FinalizeStoppedSessionAsync)
            TelemetryHdl->>Db: 1. Cập nhật Session.State = BILLED<br/>2. Tạo Invoice dựa trên số tiền thực tế sạc<br/>3. Giải phóng trạng thái Trụ = AVAILABLE
            Db-->>TelemetryHdl: Lưu thành công
            TelemetryHdl->>User: Gửi Push Notification thông báo hoàn thành (Lý do: TARGET_AMOUNT_REACHED)
        end
    end
```
