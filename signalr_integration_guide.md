# Hướng dẫn tích hợp SignalR — React Native (Expo)

## Tổng quan luồng

```
ESP32 ──MQTT──▶ MqttWorker ──▶ TelemetryHandler ──▶ RealtimeNotifier
                                                            │
                                                   IChargingHubContext
                                                            │
                                               ChargingHubContext.SendTelemetryToGroupAsync
                                                            │
                                                   SignalR Group (sessionId)
                                                            │
                                                   React Native App ◀── ReceiveTelemetry
```

## Backend — Những gì đã thay đổi

### 1. `ChargingHub.cs` — Thêm `[Authorize]` + Logging
- Hub yêu cầu JWT hợp lệ để kết nối
- `OnConnectedAsync` / `OnDisconnectedAsync` log connection lifecycle
- `SubscribeToSession(sessionId)` / `UnsubscribeFromSession(sessionId)` để client tham gia/rời group

### 2. `RealtimeNotifier.cs` — Bổ sung payload
Payload `ReceiveTelemetry` bây giờ gồm:

| Field | Type | Mô tả |
|-------|------|--------|
| `sessionId` | `string (Guid)` | ID phiên sạc |
| `chargerCode` | `string` | Mã trụ sạc |
| `state` | `string` | `CREATED / RUNNING / PAUSED / STOPPED` |
| `energyKwh` | `number` | Tổng năng lượng tích lũy (kWh) |
| `energyWhTotal` | `number?` | Wh thô từ ESP32 (nullable) |
| `voltage` | `number?` | Điện áp (V) (nullable) |
| `current` | `number?` | Dòng điện (A) (nullable) |
| `powerW` | `number?` | Công suất (W) (nullable) |
| `cost` | `number` | Chi phí tích lũy (VND) |
| `timestamp` | `string (ISO 8601)` | Thời điểm gửi (UTC) |

### 3. `Program.cs` — Fixes quan trọng
- **CORS**: `SetIsOriginAllowed(_ => true)` — cho phép React Native Expo (không có fixed origin)
- **JWT Events**: SignalR đọc token từ query string `?access_token=<jwt>` thay vì header
- **Middleware order**: `UseCors` ▶ `UseAuthentication` ▶ `UseAuthorization`

---

## React Native — Cài đặt

```bash
npm install @microsoft/signalr
```

---

## React Native — Hook `useChargingTelemetry`

Tạo file `hooks/useChargingTelemetry.ts`:

```typescript
import { useEffect, useRef, useState } from 'react';
import * as signalR from '@microsoft/signalr';

export interface TelemetryData {
  sessionId: string;
  chargerCode: string;
  state: 'CREATED' | 'RUNNING' | 'PAUSED' | 'STOPPED';
  energyKwh: number;
  energyWhTotal: number | null;
  voltage: number | null;
  current: number | null;
  powerW: number | null;
  cost: number;
  timestamp: string;
}

interface UseChargingTelemetryOptions {
  sessionId: string;
  accessToken: string;        // JWT từ AsyncStorage
  baseUrl: string;            // e.g. "http://192.168.x.x:5000"
}

export function useChargingTelemetry({
  sessionId,
  accessToken,
  baseUrl,
}: UseChargingTelemetryOptions) {
  const [telemetry, setTelemetry] = useState<TelemetryData | null>(null);
  const [connectionState, setConnectionState] = useState<'connecting' | 'connected' | 'disconnected'>('connecting');
  const connectionRef = useRef<signalR.HubConnection | null>(null);

  useEffect(() => {
    if (!sessionId || !accessToken) return;

    const connection = new signalR.HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/charging?access_token=${accessToken}`, {
        // Ưu tiên WebSocket, fallback sang LongPolling nếu cần
        transport: signalR.HttpTransportType.WebSockets,
        skipNegotiation: true,
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(signalR.LogLevel.Information)
      .build();

    // Nhận telemetry realtime
    connection.on('ReceiveTelemetry', (data: TelemetryData) => {
      setTelemetry(data);
    });

    connection.onreconnecting(() => setConnectionState('connecting'));
    connection.onreconnected(() => setConnectionState('connected'));
    connection.onclose(() => setConnectionState('disconnected'));

    const start = async () => {
      try {
        await connection.start();
        setConnectionState('connected');
        // Đăng ký nhận telemetry của session này
        await connection.invoke('SubscribeToSession', sessionId);
      } catch (err) {
        console.error('SignalR connection failed:', err);
        setConnectionState('disconnected');
      }
    };

    start();
    connectionRef.current = connection;

    return () => {
      // Cleanup: unsubscribe và đóng kết nối
      connection.invoke('UnsubscribeFromSession', sessionId).catch(() => {});
      connection.stop();
    };
  }, [sessionId, accessToken, baseUrl]);

  return { telemetry, connectionState };
}
```

---

## React Native — Sử dụng trong Screen

```typescript
import { useChargingTelemetry } from '@/hooks/useChargingTelemetry';

const BACKEND_URL = 'http://192.168.1.x:5000'; // IP máy dev, không dùng localhost

export default function ChargingMonitorScreen({ sessionId }: { sessionId: string }) {
  const token = useAuthStore((s) => s.accessToken); // lấy JWT từ store

  const { telemetry, connectionState } = useChargingTelemetry({
    sessionId,
    accessToken: token!,
    baseUrl: BACKEND_URL,
  });

  return (
    <View>
      <Text>Trạng thái kết nối: {connectionState}</Text>
      {telemetry && (
        <>
          <Text>Trạng thái sạc: {telemetry.state}</Text>
          <Text>Điện áp: {telemetry.voltage ?? 0} V</Text>
          <Text>Dòng điện: {telemetry.current ?? 0} A</Text>
          <Text>Công suất: {telemetry.powerW ?? 0} W</Text>
          <Text>Năng lượng: {telemetry.energyKwh.toFixed(3)} kWh</Text>
          <Text>Chi phí: {telemetry.cost.toLocaleString()} VND</Text>
          <Text>Cập nhật: {new Date(telemetry.timestamp).toLocaleTimeString()}</Text>
        </>
      )}
    </View>
  );
}
```

---

## Lưu ý quan trọng

> [!IMPORTANT]
> **`skipNegotiation: true`** chỉ hoạt động khi `transport: WebSockets`. Nếu muốn dùng LongPolling (hỗ trợ tốt hơn trên mạng yếu), bỏ `skipNegotiation` và thêm `accessTokenFactory` thay vì query string:
> ```typescript
> .withUrl(`${baseUrl}/hubs/charging`, {
>   accessTokenFactory: () => accessToken,
> })
> ```

> [!WARNING]
> React Native chạy trên **device thật/emulator** phải dùng IP LAN của máy dev (ví dụ `192.168.1.x`), **không dùng `localhost`**.

> [!TIP]
> Nếu dùng Expo Go, bạn có thể lấy địa chỉ backend qua biến môi trường:
> ```typescript
> // .env
> EXPO_PUBLIC_API_URL=http://192.168.1.x:5000
> ```

---

## Hub endpoint

```
ws://[backend-host]/hubs/charging?access_token=<JWT>
```

Hub method client gọi:
- `SubscribeToSession(sessionId: string)` — đăng ký nhận telemetry
- `UnsubscribeFromSession(sessionId: string)` — hủy đăng ký

Server push event:
- `ReceiveTelemetry` — nhận `TelemetryData` object
