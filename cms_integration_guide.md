# Hướng dẫn tích hợp SignalR cho CMS — Xem realtime phiên sạc

## Tổng quan luồng

```
Backend API ──▶ CMS Web App ──SignalR──▶ ChargingHub
     │                                       │
     └─ GET /api/v1/admin/charging-sessions   └─ ReceiveTelemetry
           (active sessions)                      (realtime data)
```

## Backend — Những gì cần chuẩn bị

### 1. Endpoint lấy danh sách phiên sạc đang hoạt động

Sử dụng endpoint hiện có:

```
GET /api/v1/admin/charging-sessions?state=RUNNING&state=PAUSED&page=1&pageSize=50
```

Hoặc thêm endpoint mới trong `AdminChargingSessionsController.cs`:

```csharp
[HttpGet("active-sessions")]
[Authorize(Roles = "ADMIN")]
public async Task<IActionResult> GetActiveSessionsForCms(
    [FromQuery] int page = 1,
    [FromQuery] int pageSize = 50,
    CancellationToken ct = default)
{
    var res = await _sessions.ListAsync(null, null, SessionState.RUNNING, null, null, page, pageSize, ct);
    return Ok(ApiResponse.Ok(res));
}
```

### 2. SignalR Hub — `ChargingHub.cs`

Hub đã sẵn sàng với:
- `[Authorize]` — yêu cầu JWT
- `SubscribeToSession(sessionId)` — đăng ký nhận telemetry
- `UnsubscribeFromSession(sessionId)` — hủy đăng ký
- `ReceiveTelemetry` — push data realtime

### 3. CORS & Authentication

Đảm bảo `Program.cs` có:
- `app.UseCors(policy => policy.SetIsOriginAllowed(_ => true))`
- SignalR đọc JWT từ query string: `?access_token=<jwt>`

---

## CMS — Cài đặt

### 1. Cài đặt package

```bash
npm install @microsoft/signalr
```

### 2. TypeScript interfaces

Tạo file `types/charging.ts`:

```typescript
export interface ActiveSession {
  id: string;
  chargerCode: string;
  userId: string;
  state: 'CREATED' | 'RUNNING' | 'PAUSED' | 'STOPPED';
  startAt: string;
  energyKwh: number;
  cost: number;
}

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
```

### 3. Hook `useChargingTelemetry`

Tạo file `hooks/useChargingTelemetry.ts`:

```typescript
import { useEffect, useRef, useState } from 'react';
import * as signalR from '@microsoft/signalr';
import { TelemetryData } from '@/types/charging';

interface UseChargingTelemetryOptions {
  sessionId: string;
  accessToken: string;
  baseUrl: string;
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
        transport: signalR.HttpTransportType.WebSockets,
        skipNegotiation: true,
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(signalR.LogLevel.Information)
      .build();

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
        await connection.invoke('SubscribeToSession', sessionId);
      } catch (err) {
        console.error('SignalR connection failed:', err);
        setConnectionState('disconnected');
      }
    };

    start();
    connectionRef.current = connection;

    return () => {
      connection.invoke('UnsubscribeFromSession', sessionId).catch(() => {});
      connection.stop();
    };
  }, [sessionId, accessToken, baseUrl]);

  return { telemetry, connectionState };
}
```

### 4. Hook `useActiveSessions`

Tạo file `hooks/useActiveSessions.ts`:

```typescript
import { useEffect, useState } from 'react';
import { ActiveSession } from '@/types/charging';

interface UseActiveSessionsOptions {
  accessToken: string;
  baseUrl: string;
  refreshInterval?: number; // ms
}

export function useActiveSessions({
  accessToken,
  baseUrl,
  refreshInterval = 30000, // 30s
}: UseActiveSessionsOptions) {
  const [sessions, setSessions] = useState<ActiveSession[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const fetchSessions = async () => {
    try {
      const response = await fetch(
        `${baseUrl}/api/v1/admin/charging-sessions?state=RUNNING&state=PAUSED&page=1&pageSize=100`,
        {
          headers: {
            Authorization: `Bearer ${accessToken}`,
            'Content-Type': 'application/json',
          },
        }
      );

      if (!response.ok) throw new Error('Failed to fetch sessions');

      const data = await response.json();
      setSessions(data.data.items || []);
      setError(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unknown error');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchSessions();
    const interval = setInterval(fetchSessions, refreshInterval);
    return () => clearInterval(interval);
  }, [accessToken, baseUrl, refreshInterval]);

  return { sessions, loading, error, refetch: fetchSessions };
}
```

---

## CMS — Component Dashboard

Tạo file `components/ChargingDashboard.tsx`:

```tsx
import React, { useState } from 'react';
import { useActiveSessions } from '@/hooks/useActiveSessions';
import { useChargingTelemetry } from '@/hooks/useChargingTelemetry';
import { ActiveSession, TelemetryData } from '@/types/charging';

interface ChargingDashboardProps {
  accessToken: string;
  baseUrl: string;
}

export function ChargingDashboard({ accessToken, baseUrl }: ChargingDashboardProps) {
  const { sessions, loading, error } = useActiveSessions({ accessToken, baseUrl });
  const [selectedSessionId, setSelectedSessionId] = useState<string | null>(null);

  const { telemetry, connectionState } = useChargingTelemetry({
    sessionId: selectedSessionId || '',
    accessToken,
    baseUrl,
  });

  if (loading) return <div>Loading active sessions...</div>;
  if (error) return <div>Error: {error}</div>;

  return (
    <div style={{ padding: '20px', fontFamily: 'Arial, sans-serif' }}>
      <h1>Charging Sessions Dashboard</h1>

      <div style={{ display: 'flex', gap: '20px' }}>
        {/* Danh sách sessions */}
        <div style={{ flex: 1, border: '1px solid #ccc', padding: '10px' }}>
          <h2>Active Sessions ({sessions.length})</h2>
          {sessions.length === 0 ? (
            <p>No active sessions</p>
          ) : (
            sessions.map((session) => (
              <div
                key={session.id}
                onClick={() => setSelectedSessionId(session.id)}
                style={{
                  padding: '10px',
                  margin: '5px 0',
                  border: selectedSessionId === session.id ? '2px solid #007bff' : '1px solid #ddd',
                  cursor: 'pointer',
                  backgroundColor: selectedSessionId === session.id ? '#f0f8ff' : 'white',
                }}
              >
                <div><strong>Session:</strong> {session.id.slice(0, 8)}...</div>
                <div><strong>Charger:</strong> {session.chargerCode}</div>
                <div><strong>State:</strong> {session.state}</div>
                <div><strong>Energy:</strong> {session.energyKwh.toFixed(3)} kWh</div>
                <div><strong>Cost:</strong> {session.cost.toLocaleString()} VND</div>
              </div>
            ))
          )}
        </div>

        {/* Chi tiết realtime */}
        <div style={{ flex: 1, border: '1px solid #ccc', padding: '10px' }}>
          <h2>Realtime Telemetry</h2>
          {!selectedSessionId ? (
            <p>Select a session to view realtime data</p>
          ) : (
            <>
              <div><strong>Connection:</strong> {connectionState}</div>
              {telemetry ? (
                <div style={{ marginTop: '10px' }}>
                  <div><strong>State:</strong> {telemetry.state}</div>
                  <div><strong>Voltage:</strong> {telemetry.voltage ?? 'N/A'} V</div>
                  <div><strong>Current:</strong> {telemetry.current ?? 'N/A'} A</div>
                  <div><strong>Power:</strong> {telemetry.powerW ?? 'N/A'} W</div>
                  <div><strong>Energy:</strong> {telemetry.energyKwh.toFixed(3)} kWh</div>
                  <div><strong>Cost:</strong> {telemetry.cost.toLocaleString()} VND</div>
                  <div><strong>Last Update:</strong> {new Date(telemetry.timestamp).toLocaleString()}</div>
                </div>
              ) : (
                <p>Waiting for telemetry data...</p>
              )}
            </>
          )}
        </div>
      </div>
    </div>
  );
}
```

---

## CMS — Sử dụng trong App

```tsx
import { ChargingDashboard } from '@/components/ChargingDashboard';

export default function AdminDashboard() {
  const accessToken = getAccessTokenFromAuth(); // từ auth system của CMS
  const baseUrl = process.env.REACT_APP_API_BASE_URL || 'https://your-api.com';

  return (
    <div>
      <ChargingDashboard accessToken={accessToken} baseUrl={baseUrl} />
    </div>
  );
}
```

---

## Lưu ý quan trọng

> [!IMPORTANT]
> **Authentication**: CMS phải gửi JWT hợp lệ qua SignalR query string `?access_token=<jwt>`

> [!WARNING]
> **CORS**: Backend phải cho phép origin của CMS domain

> [!TIP]
> **WebSocket vs LongPolling**: 
> - Web app có thể dùng WebSocket trực tiếp
> - Nếu firewall chặn WebSocket, SignalR tự động fallback sang LongPolling

> [!NOTE]
> **Performance**: 
> - Fetch active sessions mỗi 30s để cập nhật list
> - SignalR duy trì kết nối realtime cho telemetry
> - Cleanup connections khi component unmount

---

## Troubleshooting

### SignalR connection failed
- Kiểm tra JWT có hợp lệ không
- Kiểm tra CORS settings
- Kiểm tra firewall cho WebSocket (port 80/443)

### No telemetry data
- Đảm bảo session đang `RUNNING` hoặc `PAUSED`
- Kiểm tra ESP32 có gửi telemetry không
- Kiểm tra MQTT connection

### CORS error
```csharp
// Program.cs
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

app.UseCors("AllowAll");
```

---

## Hub endpoint

```
wss://[backend-host]/hubs/charging?access_token=<JWT>
```

**Client methods:**
- `SubscribeToSession(sessionId: string)`
- `UnsubscribeFromSession(sessionId: string)`

**Server events:**
- `ReceiveTelemetry` → `TelemetryData`