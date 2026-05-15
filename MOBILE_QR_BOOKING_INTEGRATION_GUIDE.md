# Mobile React Native QR Booking Integration Guide

Tai lieu nay huong dan app React Native tich hop luong QR moi:

- Charger/ESP32 lay QR token ngan han tu backend va hien thi tren man hinh tru sac.
- Mobile app scan QR va gui nguyen chuoi `qrCodeData` len backend.
- Backend la noi duy nhat validate QR, GPS, trang thai tru va booking.
- App chi tiep tuc tao charging session khi backend tra `success = true`.

## 1. Luong tong quan

```mermaid
sequenceDiagram
    participant App as React Native App
    participant API as Backend API
    participant Charger as Charger/ESP32

    Charger->>API: Lay QR token ngan han qua MQTT
    Charger->>Charger: Hien thi QR chua qrCodeData
    App->>App: Scan QR
    App->>API: POST /api/v1/bookings/scan-qr
    API->>API: Validate HMAC + expiry + GPS + booking
    API-->>App: Tra chargerId, chargerCode, price config
    App->>API: POST /api/v1/charging-sessions
    App->>API: POST /api/v1/charging-sessions/{sessionId}/start
```

## 2. Dieu kien mobile can co

- JWT cua user dang dang nhap.
- Quyen camera de scan QR.
- Quyen location de lay `userLat`, `userLng`.
- QR scanner library, vi du:
  - `expo-camera` neu app dung Expo.
  - `react-native-vision-camera` neu app bare React Native.
- HTTP client bat ky: `fetch`, `axios`, `ky`.

## 3. ApiResponse wrapper

Backend boc response theo format:

```json
{
  "success": true,
  "message": "optional message",
  "data": {}
}
```

Khi loi:

```json
{
  "success": false,
  "message": "Mo ta loi",
  "errorCode": "QR_ERROR"
}
```

Mobile nen check theo ca HTTP status va field `success`.

## 4. Scan QR endpoint

### Request

```http
POST /api/v1/bookings/scan-qr
Authorization: Bearer <jwt>
Content-Type: application/json
```

Payload:

```json
{
  "userLat": 10.762622,
  "userLng": 106.660172,
  "qrCodeData": "Q1|CHG_001|tfdx40|8f2cA9bK|a91bC2dE3fG0qQ"
}
```

Luu y:

- `qrCodeData` la nguyen chuoi app doc tu QR, khong tach, khong sua.
- App khong can gui `chargerCode`.
- App khong tu validate HMAC/expiry.
- Backend se tu lay `chargerCode` tu QR token.

### Response thanh cong

```json
{
  "success": true,
  "data": {
    "status": "SUCCESS",
    "message": "Xac nhan thanh cong.",
    "data": {
      "isReserved": true,
      "bookingId": "BK-AB12CD34",
      "chargerId": "11111111-2222-3333-4444-555555555555",
      "chargerCode": "CHG_001",
      "config": {
        "pricePerKwh": 3500,
        "maxPower": 22000,
        "suggestedTarget": null
      }
    }
  }
}
```

Trong code mobile, sau khi unwrap `ApiResponse`, payload QR nam o:

```ts
const qr = response.data;
const scanData = qr.data;
const chargerId = scanData.chargerId;
```

### Loi thuong gap

- QR het han: user can scan lai QR moi tren man hinh tru.
- Sai vi tri GPS: user phai den gan tru hon, backend dang gioi han 200m.
- Tru da co nguoi khac dat: khong duoc tao session.
- Tru dang `OCCUPIED`, `FAULT`, `OFFLINE`, `MAINTENANCE`: khong duoc sac.

## 5. Tao charging session

Sau khi scan QR thanh cong, app dung `chargerId` backend tra ve de tao session.

```http
POST /api/v1/charging-sessions
Authorization: Bearer <jwt>
Content-Type: application/json
```

### Tru da duoc dat truoc

Neu `scanData.isReserved == true`, backend da doi booking cua user sang `Active`. App tao session:

```json
{
  "chargerId": "11111111-2222-3333-4444-555555555555",
  "targetAmount": 100000
}
```

### Khach vang lai

Neu `scanData.isReserved == false`, app nen gui lai `qrCodeData` khi tao session de backend dam bao user da scan QR hop le tai tru:

```json
{
  "chargerId": "11111111-2222-3333-4444-555555555555",
  "targetAmount": 100000,
  "qrCodeData": "Q1|CHG_001|tfdx40|8f2cA9bK|a91bC2dE3fG0qQ"
}
```

Luu y:

- `targetAmount` co the `null` neu app cho phep sac khong dat gioi han.
- Neu `targetAmount` khac `0`, backend yeu cau toi thieu `100000`.
- Voi tru `RESERVED`, backend yeu cau booking da `Active`, tuc user phai scan QR truoc.

Response:

```json
{
  "success": true,
  "data": {
    "id": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
    "userId": "99999999-8888-7777-6666-555555555555",
    "chargerId": "11111111-2222-3333-4444-555555555555",
    "displayName": "Fast Charger 01",
    "state": "CREATED",
    "startAt": null,
    "endAt": null,
    "energyKwh": 0,
    "cost": 0,
    "targetAmount": 100000,
    "currency": "VND",
    "invoiceId": null
  }
}
```

## 6. Start session

Sau khi tao session thanh cong, app goi:

```http
POST /api/v1/charging-sessions/{sessionId}/start
Authorization: Bearer <jwt>
```

Response:

```json
{
  "success": true,
  "data": {
    "id": "cmd-guid",
    "chargerId": "11111111-2222-3333-4444-555555555555",
    "sessionId": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
    "type": "START",
    "status": "QUEUED",
    "requestedAt": "2026-05-14T10:00:00Z",
    "ackedAt": null,
    "failedAt": null,
    "errorMessage": null
  }
}
```

Sau response nay, lenh START moi dang o trang thai `QUEUED`. App nen chuyen UI sang trang thai "dang khoi dong tru sac" va cho realtime/telemetry hoac reload session de biet khi nao session sang `RUNNING`.

## 7. Suggested React Native client

```ts
type ApiResponse<T> = {
  success: boolean;
  message?: string;
  data?: T;
  errorCode?: string;
};

type ScanQrResponse = {
  status: 'SUCCESS' | 'ERROR';
  message: string;
  data: {
    isReserved: boolean;
    bookingId?: string | null;
    chargerId: string;
    chargerCode: string;
    config: {
      pricePerKwh: number;
      maxPower: number;
      suggestedTarget?: number | null;
    };
  } | null;
};

async function apiPost<T>(
  baseUrl: string,
  path: string,
  token: string,
  body?: unknown
): Promise<T> {
  const res = await fetch(`${baseUrl}${path}`, {
    method: 'POST',
    headers: {
      Authorization: `Bearer ${token}`,
      'Content-Type': 'application/json',
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  });

  const json = (await res.json()) as ApiResponse<T>;

  if (!res.ok || !json.success) {
    throw new Error(json.message || `Request failed: ${res.status}`);
  }

  return json.data as T;
}
```

## 8. Full flow example

```ts
type SessionDetail = {
  id: string;
  chargerId: string;
  state: string;
  targetAmount?: number | null;
};

type CommandResponse = {
  id: string;
  chargerId: string;
  sessionId: string;
  type: string;
  status: string;
};

export async function scanQrAndStartCharging(params: {
  baseUrl: string;
  token: string;
  qrCodeData: string;
  userLat: number;
  userLng: number;
  targetAmount?: number | null;
}) {
  const scan = await apiPost<ScanQrResponse>(
    params.baseUrl,
    '/api/v1/bookings/scan-qr',
    params.token,
    {
      userLat: params.userLat,
      userLng: params.userLng,
      qrCodeData: params.qrCodeData,
    }
  );

  if (scan.status !== 'SUCCESS' || !scan.data) {
    throw new Error(scan.message || 'QR scan failed');
  }

  const createSessionPayload: {
    chargerId: string;
    targetAmount?: number | null;
    qrCodeData?: string;
  } = {
    chargerId: scan.data.chargerId,
    targetAmount: params.targetAmount ?? null,
  };

  if (!scan.data.isReserved) {
    createSessionPayload.qrCodeData = params.qrCodeData;
  }

  const session = await apiPost<SessionDetail>(
    params.baseUrl,
    '/api/v1/charging-sessions',
    params.token,
    createSessionPayload
  );

  const startCommand = await apiPost<CommandResponse>(
    params.baseUrl,
    `/api/v1/charging-sessions/${session.id}/start`,
    params.token
  );

  return {
    scan,
    session,
    startCommand,
  };
}
```

## 9. UI state suggestion

Mobile nen chia man hinh thanh cac state ro rang:

1. `camera_permission_required`
2. `location_permission_required`
3. `scanning_qr`
4. `validating_qr`
5. `confirm_target_amount`
6. `creating_session`
7. `starting_charger`
8. `charging_running`
9. `error`

Neu loi QR het han, quay ve `scanning_qr` va yeu cau user scan lai QR moi tren tru.

## 10. SignalR cho man hinh sac

Sau khi co `session.id`, app co the ket noi SignalR hub:

```text
/hubs/charging?access_token=<jwt>
```

Sau khi connected, goi hub method:

```ts
connection.invoke('SubscribeToSession', sessionId);
```

Backend se gui event:

- `ReceiveTelemetry`
- `ReceiveSessionEnded`

Khi thoat man hinh sac:

```ts
connection.invoke('UnsubscribeFromSession', sessionId);
```

## 11. Checklist cho mobile

- Khong parse QR token de lay chargerCode tren app cho nghiep vu chinh.
- Khong tu validate HMAC/expiry tren app.
- Luon gui GPS moi nhat khi scan QR.
- Luu lai `qrCodeData` trong memory sau scan de tao session cho khach vang lai.
- Khong luu `qrCodeData` lau dai vao storage.
- Neu tao session/start fail, hien message backend tra ve.
- Khi START tra `QUEUED`, chua coi la dang sac cho den khi session/telemetry bao `RUNNING`.
