# Báo Cáo Phân Tích & Luồng Hoạt Động Chức Năng Gợi Ý Sạc Theo Hành Trình (Journey Charging)

Tài liệu này được biên soạn để phục vụ làm báo cáo đồ án / báo cáo kỹ thuật. Tài liệu mô tả chi tiết cơ chế, công thức tính toán và biểu đồ luồng hoạt động (**Sequence Diagram**) của chức năng **Gợi ý sạc điện thông minh theo hành trình (Journey Charging)**.

---

## 1. Tổng Quan Nghiệp Vụ

Chức năng **Sạc theo hành trình** hỗ trợ người dùng xe điện ước tính lượng điện năng cần sạc thêm và gợi ý trạm sạc thích hợp nằm trên tuyến đường di chuyển (dựa trên dữ liệu dẫn đường từ Google Maps).

### 🧮 Thuật toán tính toán năng lượng & chi phí (`Compute`):
Đầu vào gồm: khoảng cách hành trình (`distanceKm`), phần trăm pin hiện tại của xe (`currentBatteryPct`), mức dự phòng an toàn mong muốn (`safetyBufferPct`), và thông số xe trong hồ sơ người dùng (`batteryCapacityKwh`, `energyConsumptionKwhPerKm`).

1.  **Năng lượng hiện có trong pin**:
    ```text
    currentEnergyKwh = batteryCapacityKwh * (currentBatteryPct / 100)
    ```
2.  **Năng lượng tiêu thụ cho chuyến đi**:
    ```text
    energyForTrip = distanceKm * energyConsumptionKwhPerKm
    ```
3.  **Năng lượng dự phòng an toàn (Safety Buffer)**:
    ```text
    safetyBufferKwh = batteryCapacityKwh * (safetyBufferPct / 100)
    ```
4.  **Tổng năng lượng yêu cầu**:
    ```text
    requiredEnergyKwh = energyForTrip + safetyBufferKwh
    ```
5.  **Năng lượng cần sạc thêm**:
    ```text
    needToChargeKwh = Max(0, requiredEnergyKwh - currentEnergyKwh)
    ```
6.  **Chi phí sạc ước tính**:
    ```text
    estimatedChargeCost = needToChargeKwh * pricePerKwh
    ```

---

## 2. Cơ Chế Gợi Ý Trạm Sạc Trên Tuyến Đường (`FindNearestChargerOnRoute`)

Khi người dùng gửi danh sách các điểm toạ độ của tuyến đường (Waypoints) từ Google Maps Directions API lên hệ thống:

1.  Mobile app gửi yêu cầu tới backend kèm:
    - `distanceKm`
    - `currentBatteryPct`
    - `safetyBufferPct`
    - `waypoints`
2.  Hệ thống xác thực user và lấy thông tin xe của user từ database.
3.  Hệ thống tính năng lượng hiện có trong pin và tổng năng lượng cần cho hành trình:
    - `currentEnergyKwh`
    - `energyForTrip`
    - `safetyBufferKwh`
    - `requiredEnergyKwh`
4.  Hệ thống lấy danh sách trụ sạc `AVAILABLE` cùng toạ độ GPS của trạm từ database.
5.  Với mỗi trụ sạc, hệ thống tính khoảng cách ngắn nhất tới bất kỳ waypoint nào trong tuyến đường bằng công thức Haversine.
6.  Chọn trạm sạc hợp lệ nhất sao cho:
    - xa tuyến đường đủ nhỏ nhất
    - nằm trong giới hạn `maxOffRouteKm`
    - nằm trong phạm vi đi được theo năng lượng hiện có
7.  Nếu cần thì hệ thống xây dựng `suggestedStation` kèm:
    - `StationId`, `StationName`, `StationAddress`
    - `DistanceFromRouteKm`
    - `RouteDistanceKm`
    - `PricePerKwh`
8.  Hệ thống trả về `JourneyCalcResponse` chứa:
    - `NeedToChargeKwh`
    - `EstimatedChargeCost`
    - `IsEnoughToContinue`
    - `SuggestedStation` (nếu có)
    - `Message` thân thiện cho người dùng

---

## 3. Biểu Đồ Luồng Hoạt Động (Sequence Diagram)

Kịch bản sau đây mô tả tổng quan 4 thành phần tham gia: Người dùng, Mobile App, Hệ thống, Database.

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng
    participant App as Mobile App
    participant System as Hệ thống
    participant DB as Database

    User->>App: Nhập điểm đến, % pin, waypoint và chế độ an toàn
    App->>System: POST /api/v1/vehicles/journey-route
    System->>DB: Lấy user và thông tin xe của user
    DB-->>System: Trả về dữ liệu user + vehicle model
    System->>DB: Lấy danh sách trụ sạc AVAILABLE và station GPS
    DB-->>System: Trả về danh sách chargers và stations
    System->>System: Tính currentEnergy, requiredEnergy, needToCharge
    System->>System: Duyệt chargers và tính Haversine với waypoints
    alt Có trạm phù hợp và cần gợi ý
        System->>System: Xây dựng suggestedStation và estimated cost
    else Không cần gợi ý trạm
        System->>System: Xác định đủ pin hoặc không có trạm phù hợp
    end
    System-->>App: Trả về JourneyCalcResponse (kèm thông tin gợi ý)
    App-->>User: Hiển thị kết quả hành trình và gợi ý trạm hoặc thông báo đủ pin
```
