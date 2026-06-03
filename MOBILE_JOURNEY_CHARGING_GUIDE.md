# Hướng Dẫn Tích Hợp API Gợi Ý Trạm Sạc & Tính Toán Hành Trình (Journey Charging) Cho Mobile App

Tài liệu này hướng dẫn chi tiết cho phía Mobile App (React Native/Expo) tích hợp các API tính toán hành trình thông minh và gợi ý trạm sạc dọc theo tuyến đường đi của xe điện.

---

## 1. Luồng Nghiệp Vụ Chính (Workflow)

```mermaid
sequenceDiagram
    autonumber
    actor User as Người dùng (Mobile App)
    participant App as Mobile App
    participant GoogleMaps as Google Maps Directions API
    participant Backend as Backend API (ASP.NET Core)
    
    User->>App: Nhập điểm đi & điểm đến, bấm "Tính hành trình"
    App->>GoogleMaps: Gọi Directions API để lấy tuyến đường
    alt Có tuyến đường khả dụng
        GoogleMaps-->>App: Trả về Quãng đường (Distance) & Danh sách tọa độ (Waypoints / Polyline)
        App->>Backend: POST /api/v1/journey-calc (gửi Distance, Waypoints, Battery, Buffer)
        alt Thành công (Có trạm sạc & Đủ điều kiện)
            Backend-->>App: Trả về chi tiết hành trình & Trạm sạc gợi ý (suggestedStation)
            App->>User: Hiển thị kết quả tính toán sạc + gợi ý trạm sạc trên bản đồ
        else Lỗi nghiệp vụ (Chưa có xe, Khoảng cách <= 0, v.v.)
            Backend-->>App: Trả về mã lỗi (ErrorCode) & thông điệp lỗi (Message)
            App->>User: Hiển thị thông báo lỗi phù hợp (ví dụ: chuyển hướng chọn xe)
        end
    else Không tìm được tuyến đường (Không có khoảng cách)
        GoogleMaps-->>App: Trả về lỗi / Không tìm thấy đường đi
        App->>User: Thông báo: "Không thể tính toán hành trình giữa hai vị trí này."
    end
```

---

## 1.1. Giải Thích Nghiệp Vụ & Dữ Liệu Đầu Vào

### ❓ API `/api/v1/journey-calc` Phục Vụ Cho Kịch Bản Nào?
API này giải quyết bài toán **lập kế hoạch sạc trước chuyến đi**:
* **Giả định**: Người dùng đang chuẩn bị di chuyển một chặng đường dài (ví dụ: từ TP.HCM đi Đà Lạt, 300km) với mức pin hiện tại là `45%`. Họ không biết liệu pin có đủ đi đến đích không, nếu không đủ thì nên dừng sạc ở trạm sạc nào dọc đường, sạc bao lâu/bao nhiêu điện và tốn bao nhiêu tiền.
* **Cách giải quyết**: Người dùng nhập điểm đến trên Mobile App. App gọi Google Maps để vẽ tuyến đường (Polyline) ➔ Có được tổng quãng đường (`distanceKm`) và danh sách các tọa độ điểm đi qua (`waypoints`) ➔ App gửi dữ liệu này lên Backend kèm theo mức `% pin hiện tại` của xe.
* **Backend trả về**:
  1. Pin hiện tại có đủ đi hết hành trình hay không (`isEnoughToContinue`).
  2. Gợi ý **1 trạm sạc khả dụng nằm sát tuyến đường nhất** (`suggestedStation`) để người dùng ghé vào sạc.
  3. Tính toán số kWh điện cần sạc thêm (`needToChargeKwh`) và số tiền ước tính (`estimatedChargeCost`) dựa theo bảng giá tại trạm sạc gợi ý đó, đảm bảo khi tới nơi người dùng vẫn còn dư một lượng pin an toàn (ví dụ: `15%` pin dự phòng).

### 📍 Waypoints Là Gì?
**Waypoints** ở đây chính là **tập hợp các tọa độ GPS (Vĩ độ - Lat, Kinh độ - Lng)** nối tiếp nhau tạo nên đường đi (Polyline) hiển thị trên bản đồ.
Backend sử dụng danh sách tọa độ này chạy thuật toán khoảng cách để lọc ra trạm sạc nào đang có khoảng cách ngắn nhất đến lộ trình di chuyển của người dùng (nằm ngay cạnh quốc lộ hoặc lệch lộ trình ít nhất).

### 📱 Làm Sao Để Lấy Waypoints Phía Mobile App?
Khi Mobile App sử dụng **Google Maps Directions API**, kết quả trả về từ Google sẽ chứa chuỗi mã hóa đường đi `routes[0].overview_polyline.points`.

Các bước xử lý trên Mobile App để gửi lên Backend:
1. **Giải mã (Decode) Polyline**: Sử dụng hàm giải mã có sẵn trong dự án `decodePolyline` tại `@/app/utils/map` để giải mã chuỗi mã hóa thành mảng tọa độ `{ latitude, longitude }[]`.
   ```typescript
   import { decodePolyline } from '@/app/utils/map';
   
   // Giải mã từ Directions API response
   const decodedCoords = decodePolyline(response.data.routes[0].overview_polyline.points);
   // Kết quả: [{ latitude: 10.762622, longitude: 106.660172 }, ...]
   ```
2. **Giảm mật độ điểm (Downsampling) xuống chính xác 30 điểm**: Việc giới hạn đúng 30 điểm tọa độ gửi lên Backend giúp tối ưu hóa dung lượng đường truyền (Payload Size) và tăng tốc độ truy vấn LINQ/SQL tại Database của Backend. Thuật toán lấy mẫu cách đều:
   ```typescript
   const targetCount = 30;
   let waypoints = [];
   if (decodedCoords.length <= targetCount) {
     waypoints = decodedCoords.map(c => ({ lat: c.latitude, lng: c.longitude }));
   } else {
     const step = decodedCoords.length / targetCount;
     for (let i = 0; i < targetCount; i++) {
       const idx = Math.min(Math.floor(i * step), decodedCoords.length - 1);
       waypoints.push({
         lat: decodedCoords[idx].latitude,
         lng: decodedCoords[idx].longitude
       });
     }
   }
   ```
3. Gửi `waypoints` này lên Backend qua trường `waypoints` trong Request Body.

---

## 2. Danh Sách API Chi Tiết

### API 1: Tính hành trình và gợi ý trạm sạc trên tuyến đường (Core API)

API này nhận vào khoảng cách chuyến đi và danh sách các tọa độ điểm (Waypoints) dọc tuyến đường di chuyển từ Google Maps, sau đó tìm kiếm trạm sạc khả dụng (`AVAILABLE`) gần tuyến đường nhất, tính toán lượng pin cần sạc thêm và chi phí sạc ước tính dựa trên đơn giá của trạm đó.

*   **URL**: `/api/v1/journey-calc`
*   **Method**: `POST`
*   **Headers**:
    ```http
    Authorization: Bearer <JWT_ACCESS_TOKEN>
    Content-Type: application/json
    ```

#### Request Payload
```json
{
  "distanceKm": 120.5,
  "currentBatteryPct": 45.0,
  "waypoints": [
    {
      "lat": 10.762622,
      "lng": 106.660172
    },
    {
      "lat": 10.823099,
      "lng": 106.629664
    }
  ],
  "safetyBufferPct": 15.0
}
```

*   **Giải thích các trường:**
    *   `distanceKm` (*double*, Bắt buộc): Khoảng cách tổng hành trình (km) nhận được từ Google Maps API.
    *   `currentBatteryPct` (*double*, Bắt buộc): Phần trăm pin hiện tại của xe người dùng (0 - 100).
    *   `waypoints` (*array*, Bắt buộc): Danh sách tọa độ các điểm dọc tuyến đường để Backend dùng tìm trạm sạc gần nhất (Haversine formula). Nên trích xuất/giảm bớt số lượng point từ polyline (khoảng 20-50 points) để giảm dung lượng request payload.
    *   `safetyBufferPct` (*double*, Không bắt buộc, Mặc định `15`): Phần trăm pin tối thiểu mong muốn giữ lại làm dự phòng khi đến điểm đến.

#### Response Payload (Thành công - 200 OK)
Trường hợp này trả về đầy đủ thông tin tính toán và trạm sạc được đề xuất dọc đường.

```json
{
  "success": true,
  "message": null,
  "data": {
    "brand": "VinFast",
    "modelName": "VF8 Eco",
    "batteryCapacityKwh": 82.0,
    "energyConsumptionKwhPerKm": 0.175,
    "distanceKm": 120.5,
    "currentBatteryPct": 45.0,
    "safetyBufferPct": 15.0,
    "requiredEnergyKwh": 33.39,
    "currentEnergyKwh": 36.9,
    "needToChargeKwh": 0.0,
    "estimatedChargeCost": 0.0,
    "isEnoughToContinue": true,
    "message": "Pin hiện tại đủ để đi 121 km. Sau hành trình còn khoảng 19% pin.",
    "suggestedStation": {
      "stationId": "48b6c501-1b91-49b5-9005-728b9cc2d54e",
      "stationName": "Trạm Sạc VinFast Quận 7",
      "stationAddress": "105 Nguyễn Thị Thập, Tân Phú, Quận 7, TP. HCM",
      "lat": 10.7412,
      "lng": 106.7214,
      "distanceFromRouteKm": 0.45,
      "chargerId": "2bfca5b1-2ff0-482a-a92c-639a04a8e9e1",
      "chargerCode": "CF-VNF-Q7-01",
      "chargerDisplayName": "Trụ Sạc Siêu Nhanh 250kW - Trụ 1",
      "pricePerKwh": 3850.0
    }
  },
  "errorCode": null
}
```

*   **Giải thích các trường trong `data`:**
    *   `brand` / `modelName`: Hãng xe và mẫu xe hiện tại đang chọn của người dùng.
    *   `batteryCapacityKwh`: Dung lượng pin mẫu xe (kWh).
    *   `energyConsumptionKwhPerKm`: Định mức tiêu thụ năng lượng của xe (kWh/km).
    *   `requiredEnergyKwh`: Tổng năng lượng cần thiết cho chuyến đi bao gồm cả lượng pin dự phòng an toàn (`(distanceKm * energyConsumptionKwhPerKm) + (batteryCapacityKwh * safetyBufferPct / 100)`).
    *   `currentEnergyKwh`: Năng lượng hiện có trong pin xe (`batteryCapacityKwh * currentBatteryPct / 100`).
    *   `needToChargeKwh`: Số lượng điện năng (kWh) cần sạc thêm. Nếu `= 0` tức là pin hiện tại đủ đi không cần sạc.
    *   `estimatedChargeCost`: Chi phí sạc ước tính (VND) tính bằng `needToChargeKwh * pricePerKwh` tại trụ sạc gợi ý.
    *   `isEnoughToContinue`: `true` nếu pin hiện có đủ đi cả chặng đường (bao gồm cả mức buffer an toàn), ngược lại là `false`.
    *   `message`: Thông điệp khuyến nghị thân thiện để hiển thị trực tiếp lên màn hình.
    *   `suggestedStation`: Đối tượng chứa thông tin trạm sạc và trụ sạc khả dụng gần hành trình nhất:
        *   `distanceFromRouteKm`: Khoảng cách lệch từ tuyến đường đi vào trạm sạc (km) theo đường chim bay.
        *   `pricePerKwh`: Đơn giá sạc tại trụ sạc này (VND/kWh).

---

### API 2: Tính toán hành trình tại một Trạm Sạc cụ thể

Dùng trong trường hợp người dùng đang ở một trạm sạc cụ thể (hoặc nhấn chọn trực tiếp 1 trạm sạc trên bản đồ) và muốn tính toán xem sạc ở đây bao nhiêu tiền, bao nhiêu điện thì đủ đi đến đích.

*   **URL**: `/api/v1/chargers/{chargerId}/journey-calc`
*   **Method**: `POST`
*   **Headers**:
    ```http
    Authorization: Bearer <JWT_ACCESS_TOKEN>
    Content-Type: application/json
    ```

#### Request Payload
```json
{
  "distanceKm": 150.0,
  "currentBatteryPct": 20.0,
  "safetyBufferPct": 15.0
}
```

#### Response Payload (Thành công - 200 OK)
```json
{
  "success": true,
  "message": null,
  "data": {
    "brand": "VinFast",
    "modelName": "VF8 Eco",
    "batteryCapacityKwh": 82.0,
    "energyConsumptionKwhPerKm": 0.175,
    "distanceKm": 150.0,
    "currentBatteryPct": 20.0,
    "safetyBufferPct": 15.0,
    "requiredEnergyKwh": 38.55,
    "currentEnergyKwh": 16.4,
    "needToChargeKwh": 22.15,
    "estimatedChargeCost": 85278.0,
    "isEnoughToContinue": false,
    "message": "Bạn cần sạc thêm 22.2 kWh (~85,278 VND) để đến nơi an toàn với 15% pin dự phòng.",
    "suggestedStation": null
  },
  "errorCode": null
}
```
*(Lưu ý: `suggestedStation` trả về `null` vì phép tính được thực hiện trực tiếp tại trạm sạc có ID truyền trên URL).*

---

### API 3: Cập nhật xe đang sử dụng của Người dùng

Khi người dùng chưa có xe trong tài khoản, Mobile App cần chuyển hướng người dùng đến màn hình chọn xe và gọi API này để lưu mẫu xe của họ trước khi có thể thực hiện tính toán hành trình.

*   **URL**: `/api/v1/users/me/vehicle`
*   **Method**: `PATCH`
*   **Headers**:
    ```http
    Authorization: Bearer <JWT_ACCESS_TOKEN>
    Content-Type: application/json
    ```

#### Request Payload
```json
{
  "vehicleModelId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```
*(Nếu muốn xóa chọn xe, gửi `vehicleModelId: null`)*

#### Response Payload (Thành công - 200 OK)
```json
{
  "success": true,
  "message": null,
  "data": "Đã cập nhật xe thành công.",
  "errorCode": null
}
```

---

## 3. Các Trường Hợp Lỗi & Cách Xử Lý Trên Mobile App

Tất cả các lỗi nghiệp vụ từ phía Backend đều trả về mã trạng thái HTTP là `400 Bad Request` kèm cấu trúc JSON chuẩn lỗi:
```json
{
  "success": false,
  "message": "<Thông báo lỗi chi tiết bằng tiếng Việt>",
  "errorCode": "<Mã lỗi viết hoa>"
}
```

Dưới đây là bảng liệt kê các trường hợp lỗi cụ thể mà Mobile App cần xử lý:

| STT | Tình huống lỗi | Response Payload | Hướng xử lý trên Mobile App |
| :--- | :--- | :--- | :--- |
| **1** | **Người dùng chưa chọn xe** | `{ "success": false, "message": "Bạn chưa chọn xe. Vui lòng cập nhật xe trong hồ sơ cá nhân.", "errorCode": "CALC_ERROR" }` | 1. Hiển thị thông báo hoặc Dialog: *"Bạn cần chọn dòng xe điện đang đi để ước lượng pin hành trình."*<br>2. Hiển thị nút bấm **"Chọn xe ngay"** để chuyển hướng người dùng sang trang Hồ sơ cá nhân / Chọn dòng xe. |
| **2** | **Không tính được khoảng cách** (VD: Khoảng cách gửi lên `<= 0`) | `{ "success": false, "message": "Khoảng cách phải lớn hơn 0.", "errorCode": "BAD_REQUEST" }` | **Cách phòng ngừa:** Mobile App kiểm tra khoảng cách trả về từ Google Maps. Nếu `= 0` hoặc lỗi, **không gọi API Backend** mà báo lỗi luôn tại giao diện.<br>**Cách xử lý:** Hiển thị thông báo *"Điểm đi và điểm đến trùng nhau hoặc không thể kết nối đường bộ."* |
| **3** | **Không gửi Waypoints tuyến đường** | `{ "success": false, "message": "Cần ít nhất một waypoint trên tuyến đường.", "errorCode": "BAD_REQUEST" }` | **Cách phòng ngừa:** Mobile App luôn phải trích xuất mảng tọa độ dọc tuyến đường từ polyline nhận được từ Google Maps API trước khi gọi API gợi ý trạm sạc. |
| **4** | **Không có trạm sạc nào trong phạm vi tuyến đường** | `{ "success": false, "message": "Không tìm thấy trạm sạc phù hợp trên tuyến đường.", "errorCode": "CALC_ERROR" }` | Hiển thị thông báo trên giao diện: *"Không tìm thấy trạm sạc nào nằm trên tuyến đường di chuyển của bạn."* |
| **5** | **Trạm sạc tìm được (hoặc được chỉ định) không có trụ sạc khả dụng** | **Trả về 200 OK (Thành công)** nhưng trường `message` trong data sẽ kết thúc bằng cụm từ:<br>`" (Hiện tại không có trụ sạc nào sẵn sàng)"` | **Xử lý trên Mobile:** Hiển thị kết quả tính toán chi phí sạc bình thường nhưng hiển thị thêm cảnh báo màu vàng/đỏ trên UI: *"Trạm sạc đề xuất hiện đang bận hoặc offline. Bạn vẫn có thể tham khảo chi phí sạc dự kiến bên dưới."* |
| **6** | **Thông số đầu vào không hợp lệ** (VD: % pin ngoài khoảng 0-100) | `{ "success": false, "message": "% pin hiện tại phải từ 0 đến 100.", "errorCode": "BAD_REQUEST" }` | Validate giá trị nhập `% Pin hiện tại` trên giao diện điện thoại trước khi bấm gửi lên server (Giới hạn ô nhập từ 0 đến 100). |

---

## 4. Hướng Dẫn Tích Hợp Trên Mobile App (Mã Mẫu)s

Dưới đây là ví dụ gọi API gợi ý trạm sạc dọc hành trình sử dụng `axios` trong React Native:

```typescript
import axios from 'axios';

interface Waypoint {
  lat: number;
  lng: number;
}

interface JourneyCalcRequest {
  distanceKm: number;
  currentBatteryPct: number;
  waypoints: Waypoint[];
  safetyBufferPct?: number;
}

const calculateJourneyOnRoute = async (
  payload: JourneyCalcRequest,
  token: string,
  navigation: any
) => {
  // Phòng ngừa trước khi gọi API
  if (payload.distanceKm <= 0) {
    alert('Không thể tính toán hành trình vì khoảng cách không hợp lệ (bằng 0 hoặc âm).');
    return;
  }
  
  if (!payload.waypoints || payload.waypoints.length === 0) {
    alert('Không tìm thấy dữ liệu đường đi từ bản đồ.');
    return;
  }

  try {
    const response = await axios.post(
      'http://<YOUR_BACKEND_URL>/api/v1/journey-calc',
      payload,
      {
        headers: {
          Authorization: `Bearer ${token}`,
          'Content-Type': 'application/json',
        },
      }
    );

    if (response.data.success) {
      const result = response.data.data;
      console.log('Thông số tính toán:', result);
      // Xử lý vẽ trạm sạc gợi ý lên bản đồ & hiển thị panel chi tiết
      return result;
    }
  } catch (error: any) {
    if (error.response) {
      const { status, data } = error.response;
      
      // Xử lý các lỗi nghiệp vụ
      if (status === 400 && data.errorCode === 'CALC_ERROR') {
        if (data.message.includes('chưa chọn xe')) {
          // Người dùng chưa có xe trong tài khoản -> Chuyển hướng
          alert('Bạn chưa chọn mẫu xe sử dụng. Hãy thiết lập xe trong hồ sơ để tiếp tục.');
          navigation.navigate('SelectVehicleScreen'); 
          return;
        }
      }
      
      // Các lỗi khác từ Backend
      alert(data.message || 'Có lỗi xảy ra khi tính toán hành trình.');
    } else {
      console.error('Network Error:', error.message);
      alert('Không thể kết nối tới máy chủ. Vui lòng kiểm tra mạng.');
    }
  }
};
```

---

## 5. Lưu Ý Về Bản Đồ & Định Vị Địa Chỉ (UI/UX Search Fallback)

Khi thực hiện tính năng tìm kiếm địa điểm đi/đến (Autocomplete) và dịch ngược tọa độ sang địa chỉ thực tế (Reverse Geocoding):
* Phía Mobile App đã triển khai cơ chế **Tự động chuyển đổi thông minh (Transparent Fallback)**:
  1. Thử gọi dịch vụ của **Google Maps API** (Places Autocomplete & Geocoding API).
  2. Nếu Google Maps trả về trạng thái từ chối `REQUEST_DENIED` (Ví dụ: do API key chưa được cấu hình kích hoạt các API này trong Google Cloud Console), ứng dụng sẽ **tự động chuyển sang sử dụng API của OpenStreetMap (Nominatim)** hoàn toàn miễn phí và không cần Key.
* Nhờ vậy, tính năng tìm kiếm địa chỉ và hiển thị nhãn địa danh tiếng Việt thay vì tọa độ thô luôn hoạt động ổn định 100% trong mọi kịch bản demo và bảo vệ đồ án tốt nghiệp.
