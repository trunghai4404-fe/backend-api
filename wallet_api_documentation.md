# Tài liệu tích hợp API Lịch sử giao dịch ví (Mobile App Integration)

Tài liệu này hướng dẫn cách gọi và cấu trúc dữ liệu trả về của 2 endpoint phục vụ cho màn hình Lịch sử giao dịch ví của người dùng.

---

## 1. Lấy danh sách lịch sử giao dịch ví (Rút gọn)

Endpoint này trả về danh sách lịch sử giao dịch ví đã phân trang. Các thông tin chi tiết về trạm sạc, trụ sạc đã được lược bỏ để tối ưu hóa hiệu năng tải danh sách.

*   **URL:** `/api/v1/wallets/me/transactions`
*   **Method:** `GET`
*   **Headers:**
    *   `Authorization: Bearer <JWT_TOKEN>`
*   **Query Parameters:**
    *   `page` (int, default: 1): Số trang cần lấy.
    *   `pageSize` (int, default: 20): Số lượng giao dịch trên một trang.

### Response mẫu (200 OK)

```json
{
  "success": true,
  "message": null,
  "data": {
    "page": 1,
    "pageSize": 20,
    "total": 5,
    "items": [
      {
        "id": "019e55c0-7da6-73c9-8b78-e6e7b0a51261",
        "walletId": "019ccd9b-43e8-783b-ab97-1ee09d8d44a6",
        "amount": -70000.0,
        "txType": "PAYMENT",
        "referenceId": "INV-ea0c83673fb644f79d84658c8df2836d",
        "description": "Thanh toán hóa đơn sạc ea0c8367",
        "createdAt": "2026-05-23T16:52:19.013752+00:00",
        "sessionId": "7c809164-e7c6-49e1-863b-ce5840a1d2a1",
        "invoiceId": "ea0c8367-3fb6-44f7-9d84-658c8df2836d",
        "paymentStatus": "SUCCESS"
      },
      {
        "id": "019e55b0-7da6-73c9-8b78-e6e7b0a51259",
        "walletId": "019ccd9b-43e8-783b-ab97-1ee09d8d44a6",
        "amount": 100000.0,
        "txType": "TOPUP",
        "referenceId": "MOCK-TOPUP-A1B2C3D4",
        "description": "Nạp tiền vào ví qua cổng VNPay",
        "createdAt": "2026-05-23T16:00:00.000000+00:00",
        "sessionId": null,
        "invoiceId": null,
        "paymentStatus": null
      }
    ]
  },
  "errorCode": null
}
```

---

## 2. Lấy thông tin chi tiết của một giao dịch ví

Endpoint này trả về thông tin chi tiết đầy đủ của một giao dịch cụ thể dựa trên `id` giao dịch. Nếu giao dịch thuộc loại thanh toán phiên sạc (`PAYMENT`), thông tin chi tiết của phiên sạc sẽ được trả về trong object `session`. Ngược lại, đối tượng `session` sẽ là `null`.

*   **URL:** `/api/v1/wallets/me/transactions/{id}`
*   **Method:** `GET`
*   **Headers:**
    *   `Authorization: Bearer <JWT_TOKEN>`

### Case A: Giao dịch thanh toán phiên sạc (Có thông tin session sạc)

#### Response mẫu (200 OK)

```json
{
  "success": true,
  "message": null,
  "data": {
    "id": "019e55c0-7da6-73c9-8b78-e6e7b0a51261",
    "walletId": "019ccd9b-43e8-783b-ab97-1ee09d8d44a6",
    "amount": -70000.0,
    "txType": "PAYMENT",
    "referenceId": "INV-ea0c83673fb644f79d84658c8df2836d",
    "description": "Thanh toán hóa đơn sạc ea0c8367",
    "createdAt": "2026-05-23T16:52:19.013752+00:00",
    "paymentStatus": "SUCCESS",
    "invoiceId": "ea0c8367-3fb6-44f7-9d84-658c8df2836d",
    "session": {
      "sessionId": "7c809164-e7c6-49e1-863b-ce5840a1d2a1",
      "stationName": "test 2",
      "stationAddress": "101 Ỷ Lan, Phú Thạnh, Hồ Chí Minh, Việt Nam",
      "chargerName": "Charger 03",
      "energyKwh": 20.023467,
      "chargingStartAt": "2026-05-23T16:51:40.66483Z",
      "chargingEndAt": "2026-05-23T16:52:08.518601Z"
    }
  },
  "errorCode": null
}
```

### Case B: Giao dịch nạp tiền/rút tiền/hoàn tiền (Không có session sạc)

#### Response mẫu (200 OK)

```json
{
  "success": true,
  "message": null,
  "data": {
    "id": "019e55b0-7da6-73c9-8b78-e6e7b0a51259",
    "walletId": "019ccd9b-43e8-783b-ab97-1ee09d8d44a6",
    "amount": 100000.0,
    "txType": "TOPUP",
    "referenceId": "MOCK-TOPUP-A1B2C3D4",
    "description": "Nạp tiền vào ví qua cổng VNPay",
    "createdAt": "2026-05-23T16:00:00.000000+00:00",
    "paymentStatus": null,
    "invoiceId": null,
    "session": null
  },
  "errorCode": null
}
```

---

## 3. Các loại giao dịch (`txType`)
Các loại giao dịch ví có thể trả về:
*   `TOPUP`: Giao dịch nạp tiền vào ví.
*   `WITHDRAW`: Giao dịch rút tiền từ ví.
*   `PAYMENT`: Giao dịch thanh toán (thanh toán hóa đơn sạc).
*   `REFUND`: Giao dịch hoàn tiền.

## 4. Trạng thái thanh toán hóa đơn (`paymentStatus`)
Chỉ hiển thị cho giao dịch loại `PAYMENT`:
*   `PENDING`: Hóa đơn chưa thanh toán/đang xử lý.
*   `SUCCESS`: Thanh toán hóa đơn thành công.
*   `FAILED`: Thanh toán hóa đơn thất bại/đã hủy.
