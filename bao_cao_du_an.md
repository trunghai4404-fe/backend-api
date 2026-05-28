# BÁO CÁO PHÂN TÍCH HỆ THỐNG SẠC XE ĐIỆN THÔNG MINH (SMART EV CHARGING SYSTEM)

Tài liệu này tổng hợp toàn bộ thông tin về đề tài nghiên cứu, bao gồm kiến trúc hệ thống, danh sách chức năng, thiết kế cơ sở dữ liệu, các luồng nghiệp vụ cốt lõi kèm sơ đồ trình tự (Sequence Diagram), quy trình giao tiếp phần cứng (IoT ESP32), chính sách khuyến mãi thành viên (Loyalty), giá điện động (Dynamic Pricing), định tuyến hành trình và hệ thống thống kê báo cáo (Analytics).

---

## 1. TỔNG QUAN ĐỀ TÀI

### 1.1. Đặt vấn đề và mục tiêu đề tài
Trong xu thế chuyển dịch năng lượng toàn cầu từ nhiên liệu hóa thạch sang năng lượng điện, số lượng xe điện (EV) tăng trưởng với tốc độ chóng mặt. Tuy nhiên, hạ tầng sạc điện tại Việt Nam vẫn đối mặt với nhiều thách thức:
*   Sự thiếu hụt và phân bổ không đều của các trạm sạc công cộng.
*   Thiếu công cụ đặt chỗ trước dẫn đến tình trạng người dùng đến trạm sạc nhưng hết chỗ, gây lãng phí thời gian.
*   Chưa có cơ chế điều phối tải lưới điện thông minh thông qua giá sạc linh hoạt.
*   Giao tiếp giữa hệ thống quản lý trung tâm và trụ sạc vật lý chưa đồng bộ thời gian thực hoặc thiếu an toàn bảo mật.

**Mục tiêu của đề tài** là xây dựng một **Hệ thống Quản lý và Vận hành Trạm Sạc Xe Điện Thông Minh** hoàn chỉnh tích hợp IoT. Hệ thống cho phép người dùng tìm kiếm trạm sạc gần nhất, đặt chỗ từ xa, quét mã QR động để xác thực check-in, giám sát tiến trình sạc theo thời gian thực và thực hiện thanh toán trực tiếp qua ví điện tử. Đồng thời, cung cấp cho quản trị viên các công cụ quản lý trạm sạc, cấu hình luật giá động, chạy các chiến dịch marketing phát voucher và theo dõi báo cáo thống kê chuyên sâu.

### 1.2. Công nghệ sử dụng trong dự án
Hệ thống được thiết kế theo kiến trúc phân lớp hướng dịch vụ (Clean Architecture) với các công nghệ chính:

```mermaid
graph TD
    subgraph Client Apps
        Mobile[Mobile App - React Native Expo]
        CMS[CMS Portal - React SPA]
    end

    subgraph API Gateway / Router
        MQTT_B[MQTT Broker - Mosquitto]
        NET_API[.NET Core 8 Web API]
    end

    subgraph Cloud & External Services
        FCM[Firebase Cloud Messaging]
        VNPay[Cổng thanh toán VNPay]
        GMap[Google Maps APIs]
    end

    subgraph Persistence Layer
        DB[(PostgreSQL Database)]
    end

    Mobile <-->|REST API / JWT| NET_API
    Mobile <-->|WebSocket - SignalR| NET_API
    CMS <-->|REST API / JWT| NET_API
    
    ESP32[Thiết bị IoT - ESP32] <-->|MQTT Protocol TCP/TLS| MQTT_B
    MQTT_B <-->|Background Worker| NET_API
    
    NET_API <--> DB
    NET_API --> FCM
    NET_API <--> VNPay
    Mobile --> GMap
```

*   **Backend System (.NET Core 8)**: Được tổ chức theo mô hình Clean Architecture gồm 4 project chính:
    *   `Backend.Domain`: Định nghĩa các thực thể cơ sở dữ liệu (Entities), kiểu dữ liệu Enum và giao diện cốt lõi.
    *   `Backend.Application`: Chứa logic nghiệp vụ hệ thống (Services), đối tượng truyền tải dữ liệu (DTOs), trình xử lý tin nhắn MQTT (Handlers) và điều hướng định tuyến.
    *   `Backend.Infrastructure`: Thực thi tích hợp cơ sở dữ liệu (EF Core với PostgreSQL), kết nối MQTT Client, tích hợp cổng thanh toán VNPay, dịch vụ SignalR và Firebase FCM.
    *   `Backend.Api`: Cung cấp RESTful API, quản lý phân quyền (JWT Authentication & Roles) và tích hợp các Hub SignalR.
*   **IoT Hardware (ESP32)**: Viết bằng ngôn ngữ C++ (Arduino framework), kết nối Internet qua WiFi, giao tiếp bảo mật với backend bằng giao thức MQTT (Message Queuing Telemetry Transport).
*   **Real-time Communication**: Sử dụng **SignalR** để đẩy dữ liệu đo đạc (Telemetry) thời gian thực lên ứng dụng di động của người dùng và **MQTT** để kết nối trực tiếp với thiết bị sạc.
*   **Database (PostgreSQL)**: Cơ sở dữ liệu quan hệ mạnh mẽ, lưu trữ giao dịch tài chính, thông tin người dùng, lịch sử sạc và cấu hình giá.
*   **Firebase Cloud Messaging (FCM)**: Gửi thông báo đẩy (Push Notification) realtime đến thiết bị di động của khách hàng.
*   **VNPay Gateway**: Tích hợp thanh toán nạp tiền vào ví điện tử nội bộ và thanh toán trực tiếp hóa đơn sạc.

---

## 2. DANH SÁCH CÁC TÍNH NĂNG VÀ CHỨC NĂNG CỐT LÕI

Hệ thống được thiết kế phục vụ cho 3 nhóm đối tượng: **Khách hàng (User - Mobile App)**, **Nhân viên vận hành (Operator - CMS)** và **Quản trị viên (Admin - CMS)**.

```
┌────────────────────────────────────────────────────────────────────────┐
│                          HỆ THỐNG TRẠM SẠC EV                          │
└───────────────────────────────────┬────────────────────────────────────┘
                                    │
         ┌──────────────────────────┼──────────────────────────┐
         ▼                          ▼                          ▼
 ┌───────────────┐          ┌───────────────┐          ┌───────────────┐
 │  MOBILE APP   │          │    CMS WEB    │          │    DEVICE     │
 │ (Khách hàng)  │          │(Admin/Operator│          │    (ESP32)    │
 └───────┬───────┘          └───────┬───────┘          └───────┬───────┘
         │                          │                          │
         ├─ Quét QR & Check-in      ├─ Cấu hình Giá Động       ├─ Kết nối MQTT & LWT
         ├─ Đặt chỗ trước (Booking) ├─ Phát hành Voucher       ├─ Gửi Telemetry (3s)
         ├─ Sạc theo Tiền mục tiêu  ├─ Thống kê Analytics      ├─ Nhận Lệnh & ACK
         ├─ Nạp ví & Thanh toán     ├─ Quản lý Trạm & Trụ      └─ Yêu cầu QR Token
         └─ Tìm trạm theo lộ trình  └─ Quản lý Người dùng
```

### 2.1. Phân hệ Khách hàng (Mobile App)
*   **Đăng ký, Đăng nhập & Xác thực**: Xác thực tài khoản qua OTP gửi về Email hoặc Số điện thoại. Hỗ trợ thay đổi thông tin cá nhân (Email, SĐT) đi kèm quy trình bảo mật xác thực OTP qua Email cũ để tránh chiếm đoạt tài khoản.
*   **Tìm kiếm & Chỉ đường trạm sạc**: Tìm trạm sạc xung quanh vị trí hiện tại dựa trên GPS, hiển thị khoảng cách, số lượng trụ sạc sẵn sàng (`AVAILABLE`) và dẫn đường.
*   **Gợi ý sạc theo hành trình (Journey Charging)**: Người dùng nhập điểm đi, điểm đến và mức pin hiện tại. Hệ thống kết hợp với dữ liệu xe để ước tính năng lượng tiêu thụ, lượng điện cần sạc thêm, chi phí dự kiến và gợi ý trạm sạc tối ưu nằm trên lộ trình di chuyển.
*   **Đặt chỗ trước trụ sạc (Booking)**: Cho phép giữ trước một trụ sạc trong một thời gian ước tính đi đường (tối đa 60 phút). Hệ thống sẽ chuyển trạng thái trụ sạc sang `RESERVED` để ngăn người khác sử dụng. Yêu cầu đặt cọc trước phí giữ chỗ (30,000 VND, có áp dụng giảm giá theo hạng thành viên).
*   **Quét QR động xác thực check-in**: Khi đến trạm, người dùng quét mã QR hiển thị trên màn hình trụ sạc để check-in và kích hoạt phiên sạc. Hệ thống kiểm tra khoảng cách định vị GPS (phải dưới 200m) và tính hợp lệ của mã QR token động (HMAC ngắn hạn 60 giây) để tránh tình trạng chụp ảnh gian lận từ xa.
*   **Vận hành & Giám sát phiên sạc**:
    *   **Sạc tự do**: Sạc đến khi đầy pin hoặc chủ động dừng.
    *   **Sạc theo số tiền mục tiêu (Target Amount Limit)**: Nhập số tiền mong muốn sạc (tối thiểu 100,000 VND). Hệ thống tự động ngắt dòng điện khi đạt hạn mức.
    *   Giám sát trực quan thông số sạc thời gian thực (Hiệu điện thế, Cường độ dòng điện, Công suất sạc, Số kWh tiêu thụ, Số tiền tích lũy và Nhiệt độ trụ sạc) thông qua biểu đồ SignalR.
*   **Ví điện tử & Thanh toán hóa đơn**:
    *   Nạp tiền vào ví điện tử nội bộ thông qua cổng thanh toán VNPay Sandbox.
    *   Tự động tất toán hóa đơn bằng ví điện tử sau khi kết thúc phiên sạc, hoặc thanh toán trực tiếp hóa đơn sạc bằng VNPay không qua ví.
    *   Tra cứu lịch sử giao dịch dòng tiền chi tiết.
*   **Hạng thành viên (Loyalty) & Voucher**:
    *   Hệ thống tích lũy điểm thưởng dựa trên hóa đơn sạc thực tế (`1,000 VND = 10 điểm * Hệ số nhân`).
    *   Nâng hạng thành viên (Bronze -> Silver -> Gold -> Platinum) dựa trên điểm tích lũy trọn đời (`lifetimePoints`). Mỗi hạng mang lại hệ số nhân điểm và mức giảm giá phí sạc / phí giữ chỗ riêng biệt.
    *   Đổi điểm tích lũy lấy các voucher giảm giá.
    *   Áp dụng voucher giảm giá (theo số tiền cố định hoặc theo phần trăm hóa đơn) trước khi thanh toán.

### 2.2. Phân hệ Quản trị & Vận hành (CMS Portal)
*   **Tổng quan Dashboard (Analytics Overview)**: Hiển thị biểu đồ doanh thu thuần, doanh thu gốc, số tiền khuyến mãi đã tài trợ, lượng điện năng tiêu thụ, số lượng giao dịch nạp ví và tỷ lệ sạc thành công.
*   **Báo cáo hiệu suất trạm sạc & hiệu suất trụ sạc (Utilization Rate)**: Tính toán thời gian sạc thực tế gối lên chu kỳ báo cáo để xác định hiệu suất hoạt động (%) của từng trụ sạc, giúp doanh nghiệp tối ưu hóa vị trí lắp đặt.
*   **Quản lý hạ tầng**: Thêm, sửa, xóa, theo dõi trạng thái hoạt động (Online, Offline, Available, Occupied, Fault, Maintenance) của các Trạm sạc và Trụ sạc.
*   **Quản lý Giá điện động (Dynamic Pricing)**: Cấu hình linh hoạt các quy tắc thay đổi giá điện theo khung giờ (Peak/Off-peak), theo tỷ lệ bận của trạm sạc (Occupancy Rate), theo ngày lễ hoặc ghi đè thủ công (Manual Override) một trụ/trạm cụ thể.
*   **Quản lý chiến dịch Voucher (Voucher Campaign)**: Phát hành voucher hàng loạt cho toàn bộ người dùng, nhóm người dùng được chọn hoặc theo hạng thành viên. Cho phép thu hồi các voucher chưa sử dụng của chiến dịch.
*   **Quản lý Thông báo đẩy (FCM Notifications)**: Soạn thảo thông báo và gửi ngay lập tức hoặc lên lịch gửi (Scheduled) đến 3 đối tượng nhận: toàn hệ thống (Broadcast), cá nhân, hoặc nhóm người dùng. Theo dõi thống kê chi tiết số lượng gửi và tỷ lệ đọc (Read Ratio).
*   **Quản lý Người dùng & Hóa đơn**: Xem thông tin tài khoản, thay đổi quyền hạn (Admin, Operator, User), khóa/mở khóa tài khoản và đối soát hóa đơn doanh thu.

---

## 3. THIẾT KẾ CƠ SỞ DỮ LIỆU (DATABASE SCHEMA - ERD)

Dưới đây là chi tiết cấu trúc bảng dữ liệu cốt lõi trong PostgreSQL, phân nhóm theo các chức năng chính.

### 3.1. Nhóm Quản lý Người dùng, Thiết bị và Xác thực

#### 1. Bảng `users` (Thông tin tài khoản)
| Cột | Kiểu dữ liệu | Ràng buộc | Mô tả |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | PK | Định danh người dùng |
| `phone` | `varchar(20)` | Unique | Số điện thoại đã xác thực |
| `pending_phone` | `varchar(20)` | | Số điện thoại chờ xác thực đổi số |
| `email` | `varchar(255)` | Unique | Email đã xác thực |
| `pending_email` | `varchar(255)` | | Email chờ xác thực đổi email |
| `full_name` | `varchar(255)` | | Họ và tên |
| `password_hash` | `text` | Not Null | Mật khẩu băm bảo mật |
| `is_verified` | `boolean` | Not Null | Trạng thái xác thực tài khoản |
| `is_active` | `boolean` | Not Null | Trạng thái hoạt động |
| `vehicle_model_id` | `uuid` | FK | Liên kết dòng xe mặc định |
| `last_login_at` | `timestamptz` | | Thời điểm đăng nhập cuối |
| `created_at` | `timestamptz` | Not Null | Ngày tạo tài khoản |

#### 2. Bảng `user_devices` (Thiết bị và FCM Token)
Lưu trữ thiết bị đăng nhập phục vụ gửi thông báo đẩy Firebase Cloud Messaging.
*   `id` (`uuid`, PK)
*   `user_id` (`uuid`, FK -> `users.id` - Cascade)
*   `fcm_token` (`varchar(500)`, Index)
*   `device_name` / `device_os` (`varchar`)
*   `last_used_at` (`timestamptz`)

#### 3. Bảng `otp_requests` (Yêu cầu mã xác thực OTP)
*   `id` (`uuid`, PK)
*   `user_id` (`uuid`, FK -> `users.id` - Cascade)
*   `purpose` (`varchar(50)`) - Các mục đích: `REGISTER`, `RESET_PASSWORD`, `VERIFY_EMAIL_CHANGE`, `VERIFY_INFO_CHANGE`
*   `code_hash` (`text`) - Mã OTP đã mã hóa
*   `expired_at` (`timestamptz`) - Thời gian hết hạn (5 phút)
*   `attempt_count` (`integer`) - Số lần nhập sai (Khóa nếu >= 5 lần)
*   `verified_at` (`timestamptz`, Nullable)

---

### 3.2. Nhóm Hạ tầng Trạm Sạc, Trụ Sạc và IoT

#### 4. Bảng `stations` (Trạm sạc)
*   `id` (`uuid`, PK)
*   `name` (`varchar(255)`) - Tên trạm sạc
*   `address` (`text`) - Địa chỉ trạm
*   `lat` / `lng` (`numeric(10,6)`) - Vĩ độ, kinh độ GPS trạm sạc
*   `status` (`text`) - Trạng thái hoạt động (`ACTIVE`, `INACTIVE`)

#### 5. Bảng `chargers` (Trụ sạc)
*   `id` (`uuid`, PK)
*   `station_id` (`uuid`, FK -> `stations.id` - Restrict)
*   `charger_code` (`varchar(100)`, Unique) - Mã code giao tiếp MQTT
*   `display_name` (`varchar(255)`)
*   `status` (`varchar(50)`) - `AVAILABLE`, `OCCUPIED`, `OFFLINE`, `FAULT`, `MAINTENANCE`, `RESERVED`
*   `max_power_w` (`integer`) - Công suất tối đa (W)
*   `price_per_kwh` (`numeric(12,2)`) - Giá điện cơ bản per kWh
*   `last_seen_at` (`timestamptz`) - Thời điểm cuối nhận Heartbeat từ ESP32

#### 6. Bảng `charger_heartbeats` (Nhật ký nhịp tim trụ sạc)
Lưu log trạng thái kết nối phần cứng gửi định kỳ (mỗi 30 giây).
*   `id` (`bigint`, PK, Identity)
*   `charger_id` (`uuid`, FK -> `chargers.id` - Restrict)
*   `ts` (`timestamptz`, Index) - Giờ thiết bị gửi
*   `device_status` (`varchar(50)`) - `ONLINE`, `OFFLINE`
*   `rssi` (`integer`) - Tín hiệu sóng WiFi (dBm)
*   `firmware_version` / `ip_address` (`varchar`)

---

### 3.3. Nhóm Phiên Sạc, Telemetry và Điều khiển

#### 7. Bảng `charging_sessions` (Phiên sạc)
*   `id` (`uuid`, PK)
*   `user_id` (`uuid`) - Người thực hiện sạc
*   `charger_id` (`uuid`, FK -> `chargers.id` - Restrict)
*   `state` (`varchar(50)`) - Trạng thái phiên: `CREATED`, `RUNNING`, `PAUSED`, `STOPPED`, `BILLED`, `COMPLETE`, `FAILED`, `CANCALLED`
*   `start_at` / `end_at` (`timestamptz`)
*   `energy_kwh` (`numeric(12,6)`) - Tổng năng lượng tiêu hao tích lũy
*   `cost` (`numeric(12,2)`) - Chi phí tích lũy tạm tính (VND)
*   `target_amount` (`numeric(12,2)`, Nullable) - Số tiền mục tiêu dừng sạc
*   `last_energy_wh_total` (`numeric(18,3)`) - Số đo Wh thô cuối cùng của thiết bị dùng tính toán delta
*   `applied_price_per_kwh` (`numeric(12,2)`) - Đơn giá điện đã chốt tại thời điểm START sạc

#### 8. Bảng `charging_telemetry` (Nhật ký dữ liệu đo đạc chi tiết)
Lưu thông số cảm biến gửi từ ESP32 lên mỗi 3 giây trong phiên sạc.
*   `id` (`bigint`, PK, Identity)
*   `charger_id` (`uuid`, FK -> `chargers.id` - Restrict)
*   `session_id` (`uuid`, FK -> `charging_sessions.id` - Restrict)
*   `ts` (`timestamptz`, Index) - Thời gian đo đạc
*   `voltage` / `current` / `power_w` / `temperature_c` (`numeric`) - Các thông số điện vật lý và nhiệt độ
*   `energy_wh_total` (`numeric(18,3)`) - Tổng điện năng tích lũy cộng dồn (Wh)
*   `payload_json` (`text`) - Bản tin JSON gốc phục vụ đối soát lỗi

#### 9. Bảng `charger_commands` (Nhật ký lệnh gửi xuống trụ sạc)
*   `id` (`uuid`, PK)
*   `charger_id` (`uuid`, FK -> `chargers.id`)
*   `session_id` (`uuid`, FK -> `charging_sessions.id`)
*   `type` (`varchar(50)`) - Loại lệnh: `START`, `PAUSE`, `RESUME`, `STOP`
*   `status` (`varchar(50)`) - Trạng thái thực thi: `QUEUED`, `SEND`, `ACKED`, `FAILED`, `TIMEOUT`
*   `requested_at` / `acked_at` / `failed_at` (`timestamptz`)
*   `error_message` (`text`)

---

### 3.4. Nhóm Đặt Chỗ, Tài Chính và Ví Điện Tử

#### 10. Bảng `bookings` (Đặt chỗ trước trụ sạc)
*   `id` (`uuid`, PK)
*   `user_id` (`uuid`, FK -> `users.id`)
*   `charger_id` (`uuid`, FK -> `chargers.id`)
*   `start_time` (`timestamptz`) - Thời điểm tạo đặt chỗ
*   `expiry_time` (`timestamptz`) - Thời điểm hết hạn giữ chỗ
*   `booking_fee` (`numeric(12,2)`) - Tiền cọc giữ chỗ (mặc định 30,000 VND)
*   `distance_km` (`double precision`) - Khoảng cách địa lý từ user tới trạm lúc đặt
*   `status` (`varchar(50)`) - `Pending`, `Active`, `Cancelled`, `Completed`
*   `booking_code` (`varchar(50)`, Unique) - Mã đặt chỗ hiển thị cho user

#### 11. Bảng `invoices` (Hóa đơn phiên sạc)
*   `id` (`uuid`, PK)
*   `session_id` (`uuid`, FK -> `charging_sessions.id`, Unique) - Liên kết phiên sạc
*   `user_id` (`uuid`) - Khách hàng phải thanh toán
*   `original_amount` (`numeric(12,2)`) - Số tiền gốc trước giảm giá
*   `discount_amount` (`numeric(12,2)`) - Số tiền được giảm do voucher
*   `amount` (`numeric(12,2)`) - Số tiền thực thu cuối cùng
*   `status` (`varchar(50)`) - `UNPAID`, `PAID`, `CANCELLED`, `REFUNDED`
*   `user_voucher_id` (`uuid`, FK -> `user_vouchers.id`) - Voucher áp dụng
*   `paid_at` (`timestamptz`) - Thời điểm thanh toán thành công

#### 12. Bảng `Wallets` (Ví điện tử nội bộ)
*   `Id` (`uuid`, PK)
*   `UserId` (`uuid`, FK -> `users.id`, Unique)
*   `Balance` (`numeric(18,2)`) - Số dư ví
*   `xmin` (`xid`) - Token hỗ trợ khóa lạc quan (Optimistic Concurrency Control) chống lỗi race condition khi thay đổi số dư

#### 13. Bảng `WalletTransactions` (Lịch sử biến động ví)
*   `Id` (`uuid`, PK)
*   `WalletId` (`uuid`, FK -> `Wallets.Id` - Cascade)
*   `Amount` (`numeric(18,2)`) - Số tiền biến động (Dương (+) nạp/hoàn, Âm (-) thanh toán)
*   `TxType` (`integer`) - Loại giao dịch: `TOPUP` (1), `PAYMENT` (2), `REFUND` (3), `BOOKING_FEE` (4), `WITHDRAW` (5)
*   `ReferenceId` (`varchar(100)`) - Mã hóa đơn hoặc mã thanh toán liên đới
*   `Description` (`varchar(500)`)

#### 14. Bảng `PaymentTransactions` (Giao dịch cổng thanh toán VNPay)
*   `Id` (`uuid`, PK)
*   `UserId` (`uuid`, FK -> `users.id`)
*   `Amount` (`numeric(18,2)`) - Số tiền thực tế chuyển khoản
*   `Provider` (`varchar(50)`) - Mặc định `VNPAY`
*   `ProviderTransactionId` (`varchar(100)`) - Mã giao dịch VNPay trả về
*   `Status` (`integer`) - `PENDING` (1), `SUCCESS` (2), `FAILED` (3)
*   `Type` (`integer`) - `TOPUP` (1), `INVOICE_PAYMENT` (2)
*   `TargetId` (`uuid`) - ID hóa đơn hoặc ID ví

---

### 3.5. Nhóm Thành Viên Thân Thiết (Loyalty) và Mã Giảm Giá (Voucher)

#### 15. Bảng `membership_tiers` (Hạng thành viên)
*   `id` (`uuid`, PK)
*   `code` (`varchar(50)`, Unique) - `BRONZE`, `SILVER`, `GOLD`, `PLATINUM`
*   `name` (`varchar(100)`)
*   `level` (`integer`, Unique) - Cấp độ hạng (1 -> 4)
*   `min_lifetime_points` (`integer`) - Điểm tối thiểu tích lũy trọn đời để đạt hạng
*   `point_multiplier` (`numeric(5,2)`) - Hệ số nhân tích điểm
*   `charging_discount_percent` / `booking_discount_percent` (`numeric`) - Chiết khấu sạc / đặt chỗ

#### 16. Bảng `user_memberships` (Membership của từng khách hàng)
*   `id` (`uuid`, PK)
*   `user_id` (`uuid`, FK -> `users.id`, Unique)
*   `tier_id` (`uuid`, FK -> `membership_tiers.id`)
*   `current_points` (`integer`) - Điểm hiện có để đổi quà
*   `lifetime_points` (`integer`) - Tổng điểm tích lũy trọn đời để xét hạng
*   `redeemed_points` / `expired_points` (`integer`)

#### 17. Bảng `point_transactions` (Nhật ký biến động điểm thưởng)
*   `id` (`uuid`, PK)
*   `user_id` (`uuid`, FK -> `users.id`)
*   `membership_id` (`uuid`, FK -> `user_memberships.id`)
*   `type` (`varchar(50)`) - `EARN` (cộng điểm), `REDEEM` (tiêu điểm đổi quà), `REFUND_DEDUCT` (trừ điểm do hủy hóa đơn)
*   `points` (`integer`) - Điểm biến động (+/-)
*   `balance_after` (`integer`) - Số dư điểm sau giao dịch

#### 18. Bảng `voucher_templates` (Mẫu voucher do quản trị thiết lập)
*   `id` (`uuid`, PK)
*   `code` / `name` / `description`
*   `discount_type` (`varchar(50)`) - `FIXED_AMOUNT`, `PERCENTAGE`
*   `discount_value` (`numeric(12,2)`) - Giá trị giảm
*   `max_discount_amount` / `min_invoice_amount` (`numeric`)
*   `applicable_type` (`varchar(50)`) - Phạm vi áp dụng: `CHARGING_INVOICE`, `BOOKING`, `TOPUP`

#### 19. Bảng `user_vouchers` (Voucher thực tế người dùng sở hữu)
*   `id` (`uuid`, PK)
*   `user_id` (`uuid`)
*   `voucher_template_id` (`uuid`, FK -> `voucher_templates.id`)
*   `voucher_code` (`varchar(100)`) - Mã code áp dụng thanh toán
*   `status` (`varchar(50)`) - `AVAILABLE`, `USED`, `EXPIRED`, `CANCELLED`
*   `issued_from` (`varchar(50)`) - `ADMIN_CAMPAIGN`, `POINT_REDEEM`, `MEMBERSHIP_REWARD`
*   `campaign_id` (`uuid`, Nullable) - FK liên kết chiến dịch phát hành

---

## 4. CHI TIẾT CÁC LUỒNG HOẠT ĐỘNG & QUY TRÌNH NGHIỆP VỤ

### 4.1. Quy trình Đặt Chỗ Trụ Sạc & Check-in (Booking & QR Check-in)
Nghiệp vụ cho phép đặt trước trụ sạc và chỉ mở khóa bằng quét QR tại chỗ khi người dùng đứng trong phạm vi 200 mét của trạm sạc.

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (App)
    participant App as Mobile App
    participant BookingSvc as Booking Service
    participant LoyaltySvc as Loyalty Service
    participant WalletRepo as Wallet Repository
    participant Db as Database (Postgres)
    participant QrSvc as ChargerQrTokenService

    Note over User, Db: GIAI ĐOẠN 1: ĐẶT CHỖ TRƯỚC (RESERVE)
    User->>App: Chọn Trụ sạc, nhập toạ độ & bấm "Đặt chỗ"
    App->>BookingSvc: POST /api/v1/bookings (chargerId, userLat, userLng)
    BookingSvc->>Db: Kiểm tra trạng thái Charger có phải AVAILABLE?
    Db-->>BookingSvc: Trạng thái Charger = AVAILABLE
    
    BookingSvc->>BookingSvc: 1. Tính khoảng cách địa lý (Haversine)<br/>2. Xác định tiền đặt cọc giữ chỗ (30k VND)
    
    BookingSvc->>LoyaltySvc: Áp dụng chiết khấu đặt cọc theo hạng thành viên
    LoyaltySvc-->>BookingSvc: Trả về số tiền cọc thực tế (bookingFee)
    
    BookingSvc->>WalletRepo: Lấy số dư Ví của User
    WalletRepo-->>BookingSvc: Trả về Wallet Balance
    
    alt Số dư ví < bookingFee
        BookingSvc-->>App: Trả về lỗi 400 (Số dư ví không đủ)
    else Số dư ví đủ
        BookingSvc->>BookingSvc: 1. Trừ tiền ví: balance = balance - bookingFee<br/>2. Tính thời gian hết hạn (timeout = distanceKm * 10 phút, kẹp [5, 60] phút)
        BookingSvc->>Db: 1. Ghi giao dịch Ví (BOOKING_FEE)<br/>2. Tạo bản ghi Booking (Status: Pending, BookingCode)<br/>3. Đổi trạng thái Charger = RESERVED
        Db-->>BookingSvc: Lưu thành công
        BookingSvc-->>App: Trả về DTO Đặt chỗ thành công (Booking Code, ExpiryTime)
        App->>User: Hiển thị đếm ngược thời gian giữ chỗ
    end

    Note over User, Db: GIAI ĐOẠN 2: XÁC THỰC CHECK-IN TẠI TRẠM (SCAN QR)
    User->>App: Di chuyển tới trạm & quét mã QR trên màn hình trụ sạc
    App->>BookingSvc: POST /api/v1/bookings/scan-qr (qrCodeData, userLat, userLng)
    
    BookingSvc->>QrSvc: Giải mã & Kiểm tra token QR (Validate HMAC + Expiry)
    QrSvc-->>BookingSvc: Trả về ChargerCode (Nếu hợp lệ)
    
    BookingSvc->>Db: Lấy tọa độ GPS của trạm sạc
    Db-->>BookingSvc: Tọa độ GPS trạm sạc
    
    BookingSvc->>BookingSvc: Tính khoảng cách thực tế giữa User và Trạm (Haversine)
    
    alt Khoảng cách > 200m
        BookingSvc-->>App: Trả về lỗi 400 "Bạn ở quá xa trụ sạc (khoảng cách > 200m)"
    else Khoảng cách <= 200m
        BookingSvc->>Db: Lấy thông tin Booking đang Pending của trụ sạc này
        Db-->>BookingSvc: Trả về bản ghi Booking
        
        alt Có Booking Pending
            alt Booking thuộc về User khác
                BookingSvc-->>App: Trả về lỗi 400 "Trụ sạc đã được đặt trước bởi người dùng khác"
            else Booking thuộc về chính User này
                BookingSvc->>Db: Cập nhật Booking.Status = Active (Check-in thành công)
                Db-->>BookingSvc: Lưu thành công
                BookingSvc-->>App: Trả về SUCCESS (IsReserved = true, BookingId)
            end
        else Không có Booking (Trụ sạc tự do)
            BookingSvc-->>App: Trả về SUCCESS (IsReserved = false)
        end
    end
    App->>User: Cho phép bấm "Bắt đầu sạc (Start)"
```

**Chính sách Hủy & Hoàn tiền cọc đặt chỗ:**
*   **Người dùng chủ động hủy hoặc Hết hạn giữ chỗ:** Hệ thống chuyển trạng thái Booking thành `Cancelled`, giải phóng trụ sạc về `AVAILABLE`. Người dùng **không được hoàn lại** phí đặt cọc giữ chỗ (30,000 VND).
*   **Trụ sạc gặp sự cố (Fault/Offline):** Nếu trụ sạc bị hỏng hoặc mất mạng trong khi có booking đang chờ, hệ thống tự động hủy booking và **hoàn trả 100% tiền đặt cọc** (giao dịch ví loại `REFUND`) vào ví người dùng để bảo vệ quyền lợi khách hàng.

---

### 4.2. Quy trình Sạc Tự Động Ngắt Theo Số Tiền Mục Tiêu (Target Amount)
Người dùng có thể thiết lập số tiền mục tiêu sạc. Hệ thống giám sát lượng điện tiêu thụ liên tục và tự động ngắt relay của trụ sạc khi chi phí sạc đạt hạn mức.

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng
    participant App as Mobile App
    participant SessionSvc as Session Service (Backend)
    participant TelemetryHdl as Telemetry Handler (Backend)
    participant CommandSvc as Command Service (Backend)
    participant Db as Database (Postgres)
    participant Charger as Trụ Sạc (Hardware - ESP32)

    User->>App: Chọn trụ sạc, nhập Số tiền mục tiêu (Ví dụ: 150,000 VND)
    App->>SessionSvc: POST /api/v1/charging-sessions (chargerId, targetAmount = 150000)
    
    SessionSvc->>Db: Lấy thông tin Ví & Kiểm tra số dư khả dụng
    Db-->>SessionSvc: Ví của User (Balance)
    
    alt Số dư ví < 150,000 VND
        SessionSvc-->>App: Trả về lỗi "Số dư ví không đủ chi trả số tiền mục tiêu"
    else Số dư ví >= 150,000 VND
        SessionSvc->>Db: Lưu phiên sạc mới (State: CREATED, target_amount = 150000)
        Db-->>SessionSvc: Lưu thành công
        SessionSvc-->>App: Trả về thông tin Session (Tạm tính)
    end

    User->>App: Cắm cáp & bấm "Bắt đầu sạc (Start)"
    App->>SessionSvc: POST /api/v1/charging-sessions/{id}/start
    SessionSvc->>Charger: Gửi lệnh START qua MQTT
    Charger-->>SessionSvc: Xác nhận ACK lệnh START
    SessionSvc->>Db: Cập nhật Session State = RUNNING, start_at = UtcNow
    Db-->>SessionSvc: Lưu thành công
    SessionSvc-->>App: Trả về trạng thái đang sạc...

    loop Chu kỳ gửi dữ liệu đo đạc (Telemetry) mỗi 3 giây
        Charger->>TelemetryHdl: Gửi dữ liệu đo đạc (EnergyWhTotal, Voltage, Current, PowerW) qua MQTT
        TelemetryHdl->>Db: Lấy thông tin Session đang chạy & đơn giá điện đã chốt
        Db-->>TelemetryHdl: Trả về Session data (TargetAmount = 150000, AppliedPrice)
        
        TelemetryHdl->>TelemetryHdl: 1. Tính deltaKwh = (EnergyWhTotal - LastEnergyWhTotal) / 1000<br/>2. Cộng dồn session.EnergyKwh & session.Cost
        TelemetryHdl->>Db: Ghi lịch sử telemetry & Cập nhật session.Cost hiện tại
        Db-->>TelemetryHdl: Lưu thành công
        TelemetryHdl-)App: Phát telemetry realtime qua SignalR (ReceiveTelemetry)
        
        alt session.Cost >= session.TargetAmount (Ví dụ: Chi phí sạc đạt 150,005 VND)
            TelemetryHdl->>CommandSvc: Yêu cầu dừng sạc (Auto-Stop Trigger)
            CommandSvc->>Charger: Gửi lệnh STOP qua MQTT xuống trụ sạc
            Charger-->>CommandSvc: Xác nhận ACK lệnh STOP (Ngắt dòng điện thực tế)
            Charger->>TelemetryHdl: Báo cáo trạng thái dừng (State = STOPPED)
            TelemetryHdl->>TelemetryHdl: Gọi xử lý kết thúc sạc (FinalizeStoppedSessionAsync)
            TelemetryHdl->>Db: 1. Cập nhật Session.State = BILLED<br/>2. Tạo Invoice dựa trên số tiền thực tế sạc<br/>3. Giải phóng trạng thái Trụ sạc = AVAILABLE
            Db-->>TelemetryHdl: Lưu thành công
            TelemetryHdl->>User: Gửi Push Notification thông báo hoàn thành (Lý do: TARGET_AMOUNT_REACHED)
        end
    end
```

---

### 4.3. Cơ chế Tính Toán Giá Điện Động (Dynamic Pricing)
Chức năng giá điện động điều phối tải lưới bằng cách thay đổi giá bán điện theo thời gian thực (Real-time). Khi người dùng khởi chạy phiên sạc (nhấn **START**), backend sẽ thực hiện **chốt giá điện** cố định cho toàn bộ phiên sạc đó nhằm bảo vệ quyền lợi người tiêu dùng khỏi biến động giá bất ngờ giữa phiên.

#### Quy tắc xác định đơn giá điện tại thời điểm `t`:
```text
final_price = base_price * time_multiplier * occupancy_multiplier * holiday_multiplier
```
*   **Quy tắc Manual Override:** Nếu tồn tại luật giá loại `MANUAL_OVERRIDE` đang có hiệu lực, công thức nhân các hệ số sẽ được bỏ qua và áp dụng trực tiếp giá cố định `fixedPricePerKwh` của luật đó.
*   **Thứ tự ưu tiên áp dụng (Scope Match):** Hệ thống lọc các quy tắc giá theo phạm vi đối tượng: `CHARGER` (Trụ sạc cụ thể - cao nhất) > `STATION` (Trạm sạc - trung bình) > `GLOBAL` (Hệ thống - thấp nhất). Nếu có nhiều luật cùng phạm vi, luật có giá trị `priority` lớn hơn và thời gian tạo mới hơn (`created_at`) sẽ được chọn.
*   **Ngưỡng giới hạn (Clamp Limits):** Giá cuối cùng sau khi nhân hệ số sẽ được kiểm soát trong khoảng từ giá sàn (`Price_min` lớn nhất của các rule hiệu lực) đến giá trần (`Price_max` nhỏ nhất của các rule hiệu lực):
    ```text
    final_price = Max(Price_min, Min(Price_max, final_price))
    ```
*   **Làm tròn:** Kết quả cuối cùng được làm tròn về bội số gần nhất của **100 VND** (Ví dụ: `3540 -> 3500`, `3560 -> 3600`).

---

### 4.4. Quy trình Tích Điểm, Nâng Hạng & Đổi Quà (Loyalty & Vouchers)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng
    participant App as Mobile App
    participant InvoiceSvc as Invoice Service
    participant LoyaltySvc as Loyalty Service
    participant Db as Database (Postgres)

    Note over User, Db: LUỒNG 1: TÍCH ĐIỂM & TỰ ĐỘNG NÂNG HẠNG (TIER UP)
    User->>App: Bấm "Thanh toán hóa đơn" (Hóa đơn sạc)
    App->>InvoiceSvc: Yêu cầu thanh toán hóa đơn sạc
    InvoiceSvc->>InvoiceSvc: Xử lý thanh toán thành công (Trừ tiền ví)
    InvoiceSvc->>LoyaltySvc: Gọi xử lý EarnPointsAsync(userId, finalAmount, invoiceId)
    
    LoyaltySvc->>Db: Lấy Membership hiện tại của User & Hạng thành viên (Tier)
    Db-->>LoyaltySvc: Membership & Tier data (Ví dụ: Tier Silver có pointMultiplier = 1.1)
    
    LoyaltySvc->>LoyaltySvc: 1. Tính base_points = floor(finalAmount / 1000) * 10<br/>2. Tính earned_points = floor(base_points * Tier.pointMultiplier)
    
    LoyaltySvc->>Db: 1. Cộng currentPoints & lifetimePoints cho User<br/>2. Ghi nhật ký bảng point_transactions (Type: EARN)
    Db-->>LoyaltySvc: Lưu thành công
    
    LoyaltySvc->>Db: Kiểm tra các mốc Hạng thành viên có minLifetimePoints > lifetimePoints hiện tại
    Db-->>LoyaltySvc: Danh sách các hạng đủ điều kiện nâng hạng
    
    alt Đạt điều kiện nâng hạng mới (Ví dụ đạt 50,000 điểm trọn đời -> Nâng lên Silver)
        LoyaltySvc->>Db: 1. Cập nhật tierId mới trong user_memberships<br/>2. Ghi nhận thời gian tierAchievedAt = UtcNow
        Db-->>LoyaltySvc: Lưu nâng hạng thành công
    end
    LoyaltySvc-->>InvoiceSvc: Hoàn thành xử lý tích điểm
    InvoiceSvc-->>App: Trả về trạng thái thanh toán thành công kèm số điểm tích lũy mới
    App->>User: Hiển thị màn hình thành công & số điểm nhận được

    Note over User, Db: LUỒNG 2: ĐỔI ĐIỂM LẤY VOUCHER (REDEEM)
    User->>App: Chọn gói đổi điểm lấy mã giảm giá mong muốn
    App->>LoyaltySvc: POST /api/v1/loyalty/redeem-voucher (exchangeOptionId)
    LoyaltySvc->>Db: Lấy thông tin Gói đổi điểm & Membership của User
    Db-->>LoyaltySvc: Trả về thông tin
    
    LoyaltySvc->>LoyaltySvc: Kiểm tra điều kiện:<br/>1. Gói còn số lượng phát hành?<br/>2. Người dùng đạt rank tối thiểu?<br/>3. Người dùng đủ điểm (currentPoints >= pointsRequired)?
    
    alt Đủ điều kiện đổi
        LoyaltySvc->>Db: Bắt đầu Transaction:<br/>1. Trừ currentPoints, cộng redeemedPoints<br/>2. Ghi Point Transaction (Type: REDEEM, points = -pointsRequired)<br/>3. Tạo User Voucher mới (Status: AVAILABLE, expiredAt = Now + validDays)<br/>4. Ghi nhận lịch sử đổi quà thành công
        Db-->>LoyaltySvc: Transaction Commit
        LoyaltySvc-->>App: Trả về thông tin mã Voucher đổi thành công
        App->>User: Thông báo thành công, voucher đã lưu vào ví cá nhân
    end
```

---

### 4.5. Quy trình Giao tiếp MQTT & Heartbeat với Phần Cứng (IoT ESP32)
Giao thức MQTT truyền tải thông điệp nhẹ, nhanh và ổn định giữa trụ sạc vật lý và backend thông qua các topic phân cấp chuẩn:

```
                  ┌──────────────────────────────┐
                  │          MQTT Broker         │
                  └──────────────┬───────────────┘
                                 ▲
       Publish                   │            Push
       Heartbeat, Telemetry, ACK │            Commands, QR Token
 ┌───────────────────────────────┴───────────────────────────────┐
 │                                                               │
 ▼                                                               ▼
ESP32 (Trụ sạc)                                           Backend Worker
 - Đo cảm biến AC                                          - MqttWorker (Chạy ngầm)
 - Bật/Tắt Relay vật lý                                    - MqttMessageDispatcher (Định tuyến)
 - Hiển thị màn hình QR                                    - Handlers (Xử lý lưu DB)
```

1.  **Thiết lập kết nối & Di chúc (Last Will and Testament - LWT):**
    *   ESP32 kết nối với Broker bằng Client ID duy nhất. ESP32 cấu hình LWT topic là `chargers/{chargerCode}/heartbeat` với payload `{ "status": "OFFLINE" }`.
    *   Nếu ESP32 bị mất nguồn hoặc ngắt WiFi đột ngột làm gãy kết nối TCP, MQTT Broker sẽ tự động gửi payload "OFFLINE" này thay cho thiết bị. Backend nhận được sẽ chuyển trạng thái trụ sạc sang `OFFLINE` ngay lập tức để đồng bộ trạng thái thực tế.
2.  **Chu kỳ nhịp tim (Heartbeat):**
    *   Định kỳ mỗi 30 giây, khi hoạt động bình thường, ESP32 publish lên topic `chargers/{chargerCode}/heartbeat` payload `{ "ts": "2026-05-26T17:00:00Z", "status": "ONLINE" }`.
    *   Backend xử lý thông điệp này qua `HeartbeatHandler` để cập nhật cột `last_seen_at` của trụ sạc trong DB.
    *   **Dự phòng (Fallback):** Một tiến trình chạy ngầm ở Backend (`ChargerOfflineWorker`) tự động quét DB mỗi 1 phút. Trụ sạc nào có `last_seen_at` quá 5 phút mà chưa nhận được heartbeat sẽ tự động chuyển sang trạng thái `OFFLINE`.
3.  **Chu kỳ đo đạc (Telemetry):**
    *   Khi trong tiến trình sạc, cứ mỗi 3 giây, ESP32 thu thập dữ liệu từ cảm biến đo đạc điện năng (Dòng điện, hiệu điện thế, công suất tiêu thụ, nhiệt độ và tổng điện năng tích lũy Wh).
    *   ESP32 publish dữ liệu dạng JSON lên topic `chargers/{chargerCode}/telemetry`.
    *   `TelemetryHandler` tiếp nhận, lưu lịch sử, cập nhật tiền sạc cho phiên, và đẩy websocket (SignalR) lên điện thoại người dùng.

---

### 4.6. Cơ chế Xác thực dynamic QR Code (Short-lived HMAC Token)
Để tránh lỗ hổng bảo mật người dùng chụp ảnh mã QR của trụ sạc mang về nhà quét mở khóa từ xa, mã QR hiển thị tại màn hình trụ sạc là **mã QR động ngắn hạn (Token có tuổi thọ 60 giây)** do Backend sinh ra bằng thuật toán mã hóa HMAC.

```mermaid
sequenceDiagram
    autonumber
    participant ESP32 as ESP32 (Trụ sạc)
    participant Broker as MQTT Broker
    participant Backend as Backend Worker
    participant App as Mobile App

    ESP32->>Broker: Subscribe topic chargers/{chargerCode}/qr/token
    ESP32->>Broker: Publish chargers/{chargerCode}/qr/request {"requestId": "CHG01-001"}
    Broker->>Backend: Chuyển tiếp yêu cầu xin mã QR mới
    
    Backend->>Backend: Sinh chuỗi QR token ngẫu nhiên ký bằng HMAC + thời gian hết hạn (60s)
    
    Backend->>Broker: Publish chargers/{chargerCode}/qr/token {"qrCodeData": "Q1|CHG01|tfdx40|...", "ttlSeconds": 60}
    Broker->>ESP32: Nhận payload thành công
    ESP32->>ESP32: Vẽ mã QR tương ứng chuỗi qrCodeData lên màn hình hiển thị
    
    Note over ESP32, App: (Chu kỳ đếm ngược 55 giây, ESP32 tự gửi request xin token mới)
    
    User->>App: Dùng camera App quét mã QR trên màn hình trụ sạc
    App->>Backend: POST /api/v1/bookings/scan-qr {"qrCodeData": "Q1|CHG01|tfdx40|...", "userLat": 10.7, "userLng": 106.6}
    
    Backend->>Backend: 1. Giải mã & kiểm tra chữ ký HMAC có hợp lệ?<br/>2. Kiểm tra token đã hết hạn 60s hay chưa?<br/>3. Kiểm tra khoảng cách GPS người dùng với trạm (Haversine <= 200m)
    
    alt Xác thực thành công
        Backend-->>App: Trả về kết quả xác thực hợp lệ kèm cấu hình trụ sạc
        App->>User: Cho phép bấm mở khóa (Start) sạc
    else Thất bại (Quá hạn / Sai chữ ký / Ở quá xa trạm)
        Backend-->>App: Từ chối yêu cầu và trả về thông báo lỗi
    end
```

---

### 4.7. Quy trình Quản lý & Phát thông báo Firebase (FCM)
Hệ thống cho phép gửi thông báo đẩy realtime qua FCM đến người dùng ngay lập tức hoặc đặt lịch hẹn gửi trong tương lai.

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Admin / Operator
    participant UI as CMS Admin Portal
    participant API as Backend API
    participant SVC as Notification Service
    participant Db as Database (Postgres)
    participant Worker as ScheduledNotificationWorker
    participant FCM as Firebase FCM

    Admin->>UI: Soạn tiêu đề, nội dung, chọn đối tượng nhận (Broadcast / Nhóm / Cá nhân)
    
    alt Gửi Ngay lập tức (Instant Send)
        Admin->>UI: Bấm "Gửi thông báo"
        UI->>API: POST /api/v1/admin/notifications { title, body, type, scheduledAt = null }
        API->>SVC: Thực thi AdminSendNotificationAsync
        SVC->>Db: Lưu bản ghi thông báo (is_sent = true, sent_at = Now)
        SVC->>Db: Truy vấn fcm_token thiết bị của người nhận mục tiêu
        Db-->>SVC: Trả về danh sách FCM tokens
        SVC->>FCM: Gửi thông điệp (SendEachForMulticastAsync - batch 500)
        FCM-->>SVC: Kết quả gửi thành công/thất bại
        API-->>UI: Báo cáo kết quả gửi thành công
        UI-->>Admin: Hiển thị Toast thông báo thành công
        
    else Lên lịch gửi trong tương lai (Scheduled Send)
        Admin->>UI: Chọn ngày & giờ hẹn gửi
        UI->>API: POST /api/v1/admin/notifications { title, body, type, scheduledAt = "2026-05-30..." }
        API->>SVC: Thực thi AdminSendNotificationAsync
        SVC->>Db: Lưu bản ghi thông báo (is_sent = false, scheduled_at = "2026-05-30...")
        API-->>UI: Thông báo lên lịch thành công (Đưa thông báo vào Hàng chờ)
    end

    Note over Worker: Hoạt động song song: ScheduledNotificationWorker quét định kỳ mỗi 30 giây
    Worker->>Db: SELECT * FROM notifications WHERE is_sent = false AND scheduled_at <= NOW()
    Db-->>Worker: Trả về các thông báo đến hạn gửi
    
    loop Duyệt từng thông báo đến hạn
        Worker->>Db: Truy vấn danh sách FCM token thiết bị
        Db-->>Worker: Trả về tokens
        Worker->>FCM: Gửi thông điệp qua FCM
        Worker->>Db: UPDATE notifications SET is_sent = true, sent_at = NOW()
    end
    Worker->>Db: SaveChangesAsync()
```

**Thống kê tỷ lệ đọc thông báo (Read Ratio):**
*   Khi người dùng nhấn vào thông báo trên điện thoại hoặc mở tab thông báo trong app di động, App gửi yêu cầu `PUT /api/v1/notifications/{id}/read` lên backend.
*   **Đối với thông báo cá nhân:** Backend cập nhật trực tiếp `is_read = true` và `read_at = DateTime.UtcNow` trên bảng `notifications`.
*   **Đối với thông báo toàn hệ thống (Broadcast):** Do có hàng vạn người dùng cùng đọc một bản ghi gốc (có `user_id = Guid.Empty`), hệ thống ghi nhận trạng thái đọc bằng cách chèn một bản ghi mới vào bảng trung gian `notification_read_statuses`.
*   Tỷ lệ đọc của thông báo hiển thị trên CMS Admin được tính bằng công thức:
    ```text
    ReadRatio = (Tổng số bản ghi đọc trong notification_read_statuses / Tổng số người dùng trong hệ thống) * 100
    ```

---

## 5. HỆ THỐNG ĐO LƯỜNG & BÁO CÁO THỐNG KÊ (ANALYTICS)

Phân hệ Analytics cung cấp các số liệu và biểu đồ trực quan giúp nhà quản lý đánh giá hiệu quả kinh doanh của toàn bộ hệ thống trạm sạc. Dữ liệu báo cáo được lọc linh hoạt theo thời gian (`FromDate` -> `ToDate`), nhóm thời gian (`day`, `week`, `month`, `quarter`), theo Trạm sạc hoặc Trụ sạc cụ thể.

### 5.1. 10 Mục Thống Kê Báo Cáo Chuyên Sâu
1.  **Dashboard Overview (Tổng quan hệ thống):** Thống kê tổng doanh thu thuần, tổng doanh thu gốc, số tiền khuyến mãi đã tài trợ, tổng tiền khách hàng nạp ví qua VNPay, số hóa đơn nợ còn treo, tổng số phiên sạc được tạo, tỷ lệ sạc thành công, tổng số kWh điện tiêu thụ và thời gian sạc trung bình.
2.  **Revenue Trend (Xu hướng doanh thu):** Phân tích biến động doanh thu thuần, doanh thu gốc và số tiền chiết khấu theo biểu đồ đường (Line Chart) qua từng ngày/tuần/tháng nhằm đánh giá hiệu quả kinh doanh theo mùa vụ.
3.  **Wallet Topups (Xu hướng nạp tiền):** Theo dõi số lượng giao dịch và dòng tiền nạp vào hệ thống để dự báo xu hướng dòng tiền nạp của người dùng.
4.  **Station Performance (Hiệu suất trạm sạc):** So sánh hiệu quả hoạt động giữa các trạm sạc khác nhau bao gồm tổng số lượt sạc, tổng sản lượng điện năng sạc (kWh), và doanh thu mang lại của từng trạm để lên kế hoạch mở rộng đầu tư.
5.  **Charger Utilization (Hiệu suất sử dụng trụ sạc):** Đo lường mức độ lãng phí công suất bằng cách tính tỷ lệ phần trăm thời gian hoạt động thực tế trên tổng thời gian của kỳ báo cáo.
    *   *Công thức tính hiệu suất sử dụng:*
        ```text
        UtilizationRate = (Tổng thời gian sạc thực tế trùng khớp trong kỳ báo cáo / Tổng số giây của kỳ báo cáo) * 100
        ```
6.  **Booking Analytics (Thống kê đặt chỗ):** Thống kê hành vi đặt trước trụ sạc của người dùng (tỷ lệ đặt chỗ thành công check-in sạc, tỷ lệ đặt chỗ bị hủy do quá hạn không đến và tổng doanh thu từ phí đặt chỗ giữ trụ).
7.  **Operational Time Series (Chuỗi thời gian vận hành):** Phối hợp các chỉ số kỹ thuật và tài chính qua thời gian (vẽ biểu đồ đa trục kết hợp số lượng phiên sạc, sản lượng kWh điện sạc và doanh thu thuần) phục vụ phân tích kỹ thuật.
8.  **User Growth (Tốc độ tăng trưởng người dùng):** Biểu đồ đo lường số lượng tài khoản đăng ký mới theo thời gian.
9.  **Membership Distribution (Cơ cấu thành viên):** Thống kê số lượng và tỷ lệ phần trăm phân bổ người dùng theo các hạng Bronze, Silver, Gold, Platinum.
10. **Voucher Performance (Hiệu quả khuyến mãi):** Đánh giá các chương trình marketing bằng cách đo lường số lượng voucher đã phát hành, số voucher đã được sử dụng thực tế, tỷ lệ chuyển đổi sử dụng (`RedemptionRate`) và tổng chi phí hệ thống đã tài trợ giảm giá cho người dùng.

---

## 6. ĐÁNH GIÁ ƯU ĐIỂM & TÍNH THỰC TIỄN CỦA ĐỀ TÀI

### 6.1. Ưu điểm nổi bật của hệ thống
*   **Kiến trúc sạch (Clean Architecture):** Mã nguồn backend được tổ chức tối ưu, tách biệt rõ ràng các tầng nghiệp vụ, giúp hệ thống dễ dàng mở rộng, bảo trì và viết các bài kiểm thử tự động (Unit Test).
*   **Real-time đồng bộ cao:** Sự kết hợp nhịp nhàng giữa giao thức MQTT (IoT phần cứng) và SignalR (Websocket kết nối Client) giúp mọi số đo cảm biến thay đổi tức thì trên màn hình di động người dùng chỉ trong 3 giây.
*   **Độ bảo mật và chống gian lận cao:** Cơ chế mã QR token động ngắn hạn (60s) ký HMAC kết hợp kiểm tra định vị GPS dưới 200m giải quyết triệt để nguy cơ người dùng chụp ảnh mã QR trụ sạc để chia sẻ mở khóa từ xa.
*   **Cơ chế Giá điện động thông minh:** Hỗ trợ linh hoạt cấu hình luật giá theo nhiều chiều (giờ cao điểm, ngày lễ, độ bận của trạm sạc) giúp tối ưu hóa doanh thu cho doanh nghiệp và tự động điều phối phân tải lưới điện giờ cao điểm.
*   **Hạ tầng Loyalty hoàn thiện:** Point System, Membership Tiers và Voucher Campaign liên kết chặt chẽ tạo nên mô hình kích cầu tiêu dùng khép kín cho dịch vụ sạc xe điện.

### 6.2. Tính thực tiễn của đề tài
Đề tài có tính thực tiễn rất lớn, có khả năng thương mại hóa hoặc áp dụng trực tiếp vào các dự án vận hành trạm sạc thực tế:
*   Mô phỏng hoàn chỉnh tương tác phần cứng qua MQTT và LWT giúp các kỹ sư nhúng dễ dàng đấu nối mạch relay vật lý của trụ sạc vào backend thông qua board ESP32.
*   Tích hợp sẵn cổng thanh toán VNPay Sandbox giúp hệ thống sẵn sàng chuyển sang môi trường VNPay Production thật bất kỳ lúc nào để thu tiền người dùng.
*   Các chỉ số phân tích chuyên sâu như Hiệu suất sử dụng trụ sạc (Utilization Rate) và Tỷ lệ chuyển đổi voucher cung cấp cho các nhà đầu tư hạ tầng sạc cơ sở số liệu chính xác để tối ưu hóa bài toán kinh tế hoàn vốn đầu tư.
