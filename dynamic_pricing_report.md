# Báo Cáo Phân Tích & Luồng Hoạt Động Chức Năng Dynamic Pricing (Giá Điện Động)

Tài liệu này được biên soạn để phục vụ làm báo cáo đồ án / báo cáo kỹ thuật. Tài liệu mô tả chi tiết kiến trúc, mô hình dữ liệu, cơ chế áp dụng rule và các biểu đồ luồng hoạt động (Sequence Diagram) của chức năng **Dynamic Pricing (Giá điện động)** trong hệ thống sạc xe điện thông minh.

---

## 1. Tổng Quan Về Chức Năng Dynamic Pricing

Chức năng **Dynamic Pricing** giúp tối ưu hóa doanh thu, điều phối tải lưới điện tại trạm sạc bằng cách tự động điều chỉnh giá sạc theo thời gian thực (Real-time) dựa trên các yếu tố:
1.  **Time Windows (Khung giờ)**: Tăng giá giờ cao điểm (Peak), giảm giá giờ thấp điểm (Off-Peak).
2.  **Occupancy Rate (Tỷ lệ bận)**: Tăng giá khi trạm có nhiều trụ đang sạc hoặc đang được đặt trước (Reserved) để khuyến khích điều phối sang trạm khác.
3.  **Holidays & Campaigns (Ngày lễ)**: Áp dụng các chiến dịch ưu đãi hoặc tăng phụ phí vào ngày nghỉ lễ đặc biệt.
4.  **Manual Override (Ghi đè thủ công)**: Đặt một mức giá cố định cho một trụ/trạm cụ thể bất chấp các quy tắc khác.

### 🧮 Công thức tính toán
Khi tính giá tại thời điểm `t` cho trụ sạc `C` tại trạm `S`:

```text
final_price = base_price * time_multiplier * occupancy_multiplier * holiday_multiplier
```

**Quy tắc đi kèm:**
*   Nếu có rule loại `MANUAL_OVERRIDE` hoạt động, công thức nhân hệ số trên sẽ được bỏ qua và thay bằng giá trị cố định `fixedPricePerKwh`.
*   Kết quả cuối cùng sẽ được kẹp giới hạn (clamp) trong khoảng `[min_price, max_price]` quy định bởi các rule đang hiệu lực.
*   **Làm tròn:** Kết quả cuối cùng được làm tròn về bội số gần nhất của **100 VND** (ví dụ: `3540 -> 3500`, `3560 -> 3600`).

---

## 2. Mô Hình Dữ Liệu (Database Schema)

Hệ thống sử dụng các bảng sau để lưu trữ cấu hình và nhật ký tính toán:

| Tên bảng | Ý nghĩa | Các trường cốt lõi |
| :--- | :--- | :--- |
| **`pricing_rules`** | Chứa thông tin cấu hình luật giá | `id`, `name`, `rule_type` (TIME_BASED, OCCUPANCY_BASED...), `scope_type` (GLOBAL, STATION, CHARGER), `priority`, `multiplier`, `fixed_price_per_kwh`, `min_price_per_kwh`, `max_price_per_kwh`, `start_at`, `end_at`, `is_active` |
| **`pricing_time_windows`** | Chi tiết các khung giờ áp dụng cho rule giờ | `id`, `pricing_rule_id` (FK), `day_of_week` (0-6), `start_time`, `end_time`, `multiplier`, `fixed_price_per_kwh`, `label` (PEAK, OFF_PEAK...) |
| **`pricing_occupancy_rules`** | Định nghĩa tỷ lệ bận của trạm sạc | `id`, `pricing_rule_id` (FK), `min_occupancy_rate`, `max_occupancy_rate`, `multiplier`, `label` |
| **`pricing_holidays`** | Cấu hình các ngày lễ | `id`, `pricing_rule_id` (FK), `name`, `holiday_date`, `start_time`, `end_time`, `multiplier`, `fixed_price_per_kwh` |
| **`pricing_calculation_logs`**| Nhật ký tính toán giá để đối soát và phân tích | `id`, `user_id`, `station_id`, `charger_id`, `session_id` (null nếu chỉ xem), `base_price_per_kwh`, `final_price_per_kwh`, `time_multiplier`, `occupancy_multiplier`, `holiday_multiplier`, `occupancy_rate`, `applied_rules_json`, `calculated_at` |

---

## 3. Biểu Đồ Luồng Hoạt Động (Sequence Diagrams)

### 3.1. Luồng Xem Giá Hiện Tại & Preview Giá (Mobile App & CMS Admin)

Khi người dùng mở ứng dụng xem chi tiết trạm sạc hoặc Admin thực hiện xem trước (Preview) giá để cấu hình, luồng dữ liệu diễn ra như sau:

```mermaid
sequenceDiagram
    autonumber
    actor Actor as Người dùng (Mobile) / Admin (CMS)
    participant App as Mobile App / CMS Portal
    participant API as Gateway / Controller
    participant Service as PricingService (Backend)
    participant Db as Database (Postgres)

    Actor->>App: Truy cập xem trạm/trụ sạc
    App->>API: GET /api/v1/me/chargers/{id}/current-price (hoặc POST /admin/pricing/preview)
    API->>Service: CalculatePriceAsync(chargerId, timestamp, userId)
    Service->>Db: Lấy thông tin Charger & Station (kiểm tra dynamic_pricing_enabled)
    Db-->>Service: Trả về thông tin trụ sạc & trạm sạc
    
    alt Dynamic Pricing bị tắt (hoặc ở cấp Trạm hoặc cấp Trụ)
        Service->>Service: finalPrice = basePrice (chargers.price_per_kwh)
    else Dynamic Pricing được kích hoạt (true)
        Service->>Db: Đếm số trụ bận (OCCUPIED/RESERVED) & tổng trụ active
        Db-->>Service: Trả về số lượng trụ
        Service->>Service: Tính Occupancy Rate (%) = (Trụ bận / Tổng trụ active) * 100
        
        Service->>Db: Truy vấn các Pricing Rules đang Active (Time/Occupancy/Holiday/Override)
        Db-->>Service: Trả về danh sách Rules thoả mãn điều kiện thời gian và Scope
        
        Service->>Service: 1. Gom nhóm & Lọc lấy Rule có Priority cao nhất ở từng loại<br/>2. Kiểm tra nếu có MANUAL_OVERRIDE -> Lấy fixedPrice<br/>3. Nếu không -> Tính final_price = base_price * các hệ số nhân<br/>4. Clamp giá trị theo min_price và max_price<br/>5. Làm tròn kết quả về bội số của 100 VND
    end
    
    Service->>Db: Ghi log tính toán vào `pricing_calculation_logs`
    Db-->>Service: Trả về log_id
    Service-->>API: Trả về DTO kết quả (finalPricePerKwh, appliedRules, pricingSnapshot)
    API-->>App: Trả về JSON Response (200 OK)
    App->>Actor: Hiển thị giá, badge loại giá (PEAK, LOW...) và thông điệp giải thích
```

---

### 3.2. Luồng Tạo & Bắt Đầu Phiên Sạc (Chốt Giá & Lập Hóa Đơn)

Khi người dùng tiến hành sạc, backend thực hiện **chốt giá** tại thời điểm bấm **START** để bảo vệ người dùng khỏi việc thay đổi giá đột ngột giữa phiên sạc. Giá chốt này được lưu trực tiếp vào phiên sạc và dùng để tính hóa đơn cuối cùng.

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Mobile)
    participant App as Mobile App
    participant SessionCtrl as Session Controller
    participant PricingSvc as Pricing Service
    participant Db as Database (Postgres)
    participant Charger as Trụ Sạc (Hardware)

    User->>App: Quét mã QR/Chọn trụ & bấm "Tạo phiên sạc"
    App->>SessionCtrl: POST /api/v1/charging-sessions (chargerId, targetAmount)
    SessionCtrl->>PricingSvc: Tính giá dự kiến tại thời điểm tạo
    PricingSvc-->>SessionCtrl: Trả về giá ước tính & pricingSnapshot
    SessionCtrl->>Db: Lưu Session mới (State: CREATED, applied_price_per_kwh, pricing_snapshot_json)
    Db-->>SessionCtrl: Lưu thành công
    SessionCtrl-->>App: Trả về Session Info (hiển thị đơn giá tạm tính trên màn hình)
    
    User->>App: Cắm cáp & bấm "Bắt đầu sạc (Start)"
    App->>SessionCtrl: POST /api/v1/charging-sessions/{id}/start
    SessionCtrl->>PricingSvc: Tính lại Dynamic Price tại thời điểm Start thực tế (Chốt giá phiên sạc)
    PricingSvc-->>SessionCtrl: Trả về đơn giá chốt & pricingSnapshot thực tế
    SessionCtrl->>Db: 1. Ghi đè applied_price_per_kwh & pricing_snapshot_json thực tế vào Session<br/>2. Cập nhật State = RUNNING, start_at = UtcNow
    Db-->>SessionCtrl: Lưu thành công
    SessionCtrl->>Charger: Gửi lệnh khởi động sạc (MQTT/OCPP Command)
    SessionCtrl-->>App: Trả về Trạng thái gửi lệnh (QUEUED/ACK)
    
    Note over User, Charger: Người dùng tiến hành sạc điện thoại / xe điện.<br/>Quá trình sạc dừng khi đầy pin, đạt giới hạn targetAmount hoặc người dùng bấm STOP.
    
    Charger->>SessionCtrl: Gửi bản tin kết thúc sạc (Energy Kwh, stop_at)
    SessionCtrl->>Db: Cập nhật Session (State: STOPPED, end_at, energy_kwh)
    Db-->>SessionCtrl: Lưu thành công
    
    SessionCtrl->>SessionCtrl: Tính toán chi phí: Cost = energy_kwh * session.applied_price_per_kwh
    SessionCtrl->>Db: Tạo Invoice mới gắn với Session (State: BILLED, amount = Cost)
    Db-->>SessionCtrl: Lưu Invoice thành công
    SessionCtrl-->>App: Gửi Push Notification báo cáo hóa đơn & chi tiết điện năng tiêu thụ cho User
```

---

## 4. Cơ Chế Đánh Giá & Độ Ưu Tiên Áp Dụng Rule

Để đảm bảo tính nhất quán khi có nhiều Rule chồng chéo lên nhau, Backend thực hiện thuật toán lọc theo thứ tự sau:

1.  **Lọc theo Trạng Thái & Thời Gian**: Chỉ lấy các rule có `is_active = true` và thời gian hiện tại nằm trong khoảng `[start_at, end_at]` (nếu có).
2.  **Lọc theo Phạm Vi (Scope Match)**:
    *   **`CHARGER`**: Áp dụng riêng cho trụ sạc được chỉ định (Độ ưu tiên cao nhất).
    *   **`STATION`**: Áp dụng cho toàn bộ trụ sạc thuộc trạm sạc được chỉ định.
    *   **`GLOBAL`**: Áp dụng trên toàn bộ hệ thống (Độ ưu tiên thấp nhất).
3.  **Sắp Xếp (Sorting)**: Sắp xếp danh sách rule theo:
    ```text
    priority DESC, created_at DESC
    ```
4.  **Lọc theo Nhóm Rule**: Backend chia ra thành 4 nhóm độc lập và lấy rule đầu tiên (có ưu tiên cao nhất) của từng nhóm:
    *   *Nhóm 1 (Time-based)*: So khớp thời gian hiện tại với các khung giờ `pricing_time_windows`.
    *   *Nhóm 2 (Occupancy-based)*: So khớp tỷ lệ bận hiện tại của trạm với `pricing_occupancy_rules`.
    *   *Nhóm 3 (Holiday)*: So khớp ngày hiện tại với danh sách ngày lễ `pricing_holidays`.
    *   *Nhóm 4 (Manual Override)*: Kiểm tra xem có lệnh override giá cố định nào không.
5.  **Thu Thập Ngưỡng Giá (Clamp Limits)**:
    *   Thu thập tất cả các giá trị `min_price_per_kwh` từ các rule phù hợp đang hoạt động $\rightarrow$ Chọn giá trị **lớn nhất** làm sàn dưới (`Price_min`).
    *   Thu thập tất cả các giá trị `max_price_per_kwh` từ các rule phù hợp đang hoạt động $\rightarrow$ Chọn giá trị **nhỏ nhất** làm trần trên (`Price_max`).
    *   Giới hạn giá cuối cùng sau khi tính toán:
        ```text
        final_price = Max(Price_min, Min(Price_max, final_price))
        ```
