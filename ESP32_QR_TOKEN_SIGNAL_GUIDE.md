# Huong dan ESP32 lay QR token ngan han tu Backend

Tai lieu nay mo ta luong moi de ESP32 khong tu sinh QR nua. Backend la noi duy nhat phat va xac thuc QR token.

## 1. Luong tong quan

```mermaid
sequenceDiagram
    participant ESP32 as ESP32 / Charger Display
    participant Broker as MQTT Broker
    participant Backend as Backend MQTT Worker
    participant App as Mobile App

    ESP32->>Broker: Subscribe chargers/{chargerCode}/qr/token
    ESP32->>Broker: Publish chargers/{chargerCode}/qr/request
    Broker->>Backend: Forward QR request
    Backend->>Backend: Generate signed short-lived token
    Backend->>Broker: Publish chargers/{chargerCode}/qr/token
    Broker->>ESP32: Receive qrCodeData
    ESP32->>ESP32: Render qrCodeData as QR image
    App->>Backend: POST /api/v1/bookings/scan-qr with qrCodeData
    Backend->>Backend: Validate HMAC + expiry + charger status + GPS + booking
```

## 2. Nguyen tac moi

- ESP32 khong giu `QrSecretKey`.
- ESP32 khong tinh HMAC.
- ESP32 chi hien thi chuoi `qrCodeData` backend tra ve.
- Mobile app scan QR va gui nguyen chuoi `qrCodeData` len backend.
- Backend validate duy nhat bang `ChargerQrTokenService`.
- Token mac dinh het han sau `Booking:QrTokenTtlSeconds`, hien tai la `60` giay.

## 3. MQTT topics

Gia su charger co ma `CHG_001`.

### ESP32 subscribe de nhan token

```text
chargers/CHG_001/qr/token
```

### ESP32 publish de yeu cau token moi

```text
chargers/CHG_001/qr/request
```

Payload:

```json
{
  "requestId": "CHG_001-000001",
  "ts": "2026-05-13T16:30:00Z"
}
```

`requestId` nen tang dan hoac la UUID ngan de ESP32 biet response nao ung voi request nao. Backend van chap nhan payload rong `{}`, nhung nen gui `requestId` de debug de hon.

## 4. Response tu backend

Khi thanh cong, backend publish ve topic `chargers/CHG_001/qr/token`:

```json
{
  "status": "SUCCESS",
  "requestId": "CHG_001-000001",
  "chargerCode": "CHG_001",
  "qrCodeData": "Q1|CHG_001|tfdx40|8f2cA9bK|a91bC2dE3fG0qQ",
  "serverTime": "2026-05-13T16:30:00Z",
  "expiresAt": "2026-05-13T16:31:00Z",
  "ttlSeconds": 60
}
```

Khi loi:

```json
{
  "status": "ERROR",
  "message": "ChargerCode khong ton tai.",
  "requestId": "CHG_001-000001",
  "chargerCode": "CHG_001",
  "serverTime": "2026-05-13T16:30:00Z"
}
```

ESP32 chi render QR khi `status == "SUCCESS"` va `qrCodeData` co gia tri.

## 5. Chu ky refresh tren ESP32

Khuyen nghi:

1. Khi boot xong va MQTT connected: subscribe `qr/token`.
2. Publish `qr/request`.
3. Khi nhan token thanh cong: render QR tu `qrCodeData`.
4. Dat timer refresh truoc khi token het han, vi du `ttlSeconds - 5`.
5. Neu mat MQTT hoac response loi: xoa QR cu hoac hien trang thai "dang lay ma".

Vi du voi TTL 60 giay:

```text
Nhan token luc 10:00:00
Render QR den 10:00:55
10:00:55 publish request moi
10:01:00 token cu het han
```

## 6. Pseudocode ESP32

```cpp
const char* chargerCode = "CHG_001";
String topicQrRequest = "chargers/" + String(chargerCode) + "/qr/request";
String topicQrToken = "chargers/" + String(chargerCode) + "/qr/token";

unsigned long nextQrRefreshMs = 0;
int requestCounter = 0;

void onMqttConnected() {
  mqtt.subscribe(topicQrToken.c_str());
  requestQrToken();
}

void requestQrToken() {
  requestCounter++;
  String requestId = String(chargerCode) + "-" + String(requestCounter);

  String payload = "{";
  payload += "\"requestId\":\"" + requestId + "\",";
  payload += "\"ts\":\"" + getIsoUtcTime() + "\"";
  payload += "}";

  mqtt.publish(topicQrRequest.c_str(), payload.c_str());
}

void onMqttMessage(char* topic, byte* payload, unsigned int length) {
  if (String(topic) != topicQrToken) return;

  String json = bytesToString(payload, length);
  StaticJsonDocument<1024> doc;
  DeserializationError err = deserializeJson(doc, json);
  if (err) return;

  const char* status = doc["status"] | "";
  if (String(status) != "SUCCESS") {
    clearQrDisplay();
    return;
  }

  const char* qrCodeData = doc["qrCodeData"] | "";
  int ttlSeconds = doc["ttlSeconds"] | 60;
  if (strlen(qrCodeData) == 0) return;

  renderQr(qrCodeData);

  int refreshAfterSeconds = max(15, ttlSeconds - 5);
  nextQrRefreshMs = millis() + refreshAfterSeconds * 1000UL;
}

void loop() {
  mqtt.loop();

  if (mqtt.connected() && nextQrRefreshMs > 0 && millis() >= nextQrRefreshMs) {
    nextQrRefreshMs = 0;
    requestQrToken();
  }
}
```

## 7. Mobile app scan QR

Sau khi user scan QR, app gui nguyen chuoi QR len backend:

```http
POST /api/v1/bookings/scan-qr
Authorization: Bearer <jwt>
Content-Type: application/json
```

```json
{
  "userLat": 10.762622,
  "userLng": 106.660172,
  "qrCodeData": "Q1|CHG_001|tfdx40|8f2cA9bK|a91bC2dE3fG0qQ"
}
```

Response thanh cong co `chargerId`, `chargerCode`, `isReserved` va cau hinh gia/cong suat. App dung `chargerId` de tao charging session.

Neu tao session cho khach vang lai tren tru `AVAILABLE`, app nen gui lai `qrCodeData` trong payload tao session:

```json
{
  "chargerId": "11111111-2222-3333-4444-555555555555",
  "targetAmount": 100000,
  "qrCodeData": "Q1|CHG_001|tfdx40|8f2cA9bK|a91bC2dE3fG0qQ"
}
```

Voi tru `RESERVED`, user bat buoc phai scan QR truoc. Backend se doi booking tu `Pending` sang `Active`; sau do app moi tao session.

## 8. Luu y bao mat

- MQTT broker nen bat username/password va ACL theo topic.
- ESP32 `CHG_001` chi nen publish `chargers/CHG_001/qr/request` va subscribe `chargers/CHG_001/qr/token`.
- Khong dua `Booking:QrSecretKey` vao firmware.
- Neu token het han, app se bi backend tu choi va user can scan QR moi.
- Neu man hinh QR bi chup lai, token chi dung duoc trong thoi gian ngan.
