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

1.  Hệ thống lấy toàn bộ danh sách các trụ sạc đang ở trạng thái sẵn sàng sạc (`AVAILABLE`).
2.  **Tính khoảng cách ngắn nhất**: Với mỗi trụ sạc, hệ thống tính khoảng cách đường chim bay ngắn nhất từ vị trí trạm sạc (`cLat`, `cLng`) tới bất kỳ điểm nào (`wp`) thuộc tập danh sách tuyến đường (`Waypoints`) thông qua công thức **Haversine**:
    ```text
    d = HaversineKm(cLat, cLng, wp.Lat, wp.Lng)
    ```
3.  **Lựa chọn**: Chọn trạm sạc có khoảng cách nhỏ nhất tới tuyến đường và trả về gợi ý `suggestedStation` kèm theo khoảng cách lệch tuyến đường (`distanceFromRouteKm`).

---

## 3. Biểu Đồ Luồng Hoạt Động (Sequence Diagram)

Kịch bản dưới đây mô tả trường hợp phổ biến: Người dùng đang chuẩn bị đi một hành trình dài và yêu cầu gợi ý trạm sạc thích hợp trên đường đi.

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant GoogleMaps as Google Maps Directions API
    participant VehicleCtrl as Vehicles Controller (Backend)
    participant VehicleSvc as Vehicle Service (Backend)
    participant Db as Database (Postgres)

    User->>App: Nhập điểm đến, chọn "Tìm trạm sạc trên hành trình"
    App->>GoogleMaps: Yêu cầu định tuyến (Directions Request)
    GoogleMaps-->>App: Trả về quãng đường (Distance) và Danh sách tọa độ tuyến đường (Waypoints)
    
    App->>VehicleCtrl: POST /api/v1/vehicles/journey-calc (distanceKm, currentBatteryPct, waypoints, safetyBufferPct)
    VehicleCtrl->>VehicleSvc: CalculateJourneyOnRouteAsync(userId, DTO)
    
    VehicleSvc->>Db: Lấy thông tin Xe hiện tại của User (bảng user_memberships / users)
    Db-->>VehicleSvc: Trả về xe (Brand, Model, batteryCapacityKwh, energyConsumptionKwhPerKm)
    
    VehicleSvc->>Db: Lấy danh sách toàn bộ Trụ sạc có trạng thái AVAILABLE kèm toạ độ GPS của trạm
    Db-->>VehicleSvc: Trả về danh sách Chargers & Stations
    
    VehicleSvc->>VehicleSvc: 1. Duyệt danh sách tìm Trạm sạc gần tuyến đường nhất (Haversine)<br/>2. Lấy đơn giá điện (pricePerKwh) của trạm được chọn làm tham chiếu
    
    VehicleSvc->>VehicleSvc: Tính toán năng lượng:<br/>1. Tính năng lượng hiện có & Tiêu thụ dự tính<br/>2. Tính lượng điện cần sạc thêm (NeedToChargeKwh)<br/>3. Tính chi phí sạc ước tính (EstimatedChargeCost)
    
    VehicleSvc-->>VehicleCtrl: Trả về DTO kết quả JourneyCalcResponse (kèm suggestedStation)
    VehicleCtrl-->>App: Trả về JSON Response (200 OK)
    
    alt Pin đủ đi suốt hành trình (NeedToChargeKwh == 0)
        App->>User: Hiển thị thông báo "Pin hiện tại đủ đi. Dự kiến còn X% khi tới nơi."
    else Cần phải sạc thêm (NeedToChargeKwh > 0)
        App->>User: Hiển thị: 1. Đề xuất sạc X kWh (~Y VND)<br/>2. Tên trạm sạc đề xuất & khoảng cách lệch lộ trình<br/>3. Nút hành động: "Dẫn đường đến trạm sạc" hoặc "Đặt chỗ trước"
    end
```
