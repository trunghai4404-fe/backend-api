# Charging Session End Flow

This guide explains how the backend tells Mobile and CMS that a charging session has ended, especially when the user starts charging with a target amount.

## Backend Flow

1. Mobile creates a charging session with `targetAmount`.
2. Mobile sends START command.
3. Charger sends telemetry through MQTT.
4. `TelemetryHandler` updates `EnergyKwh` and `Cost`.
5. When `Cost >= TargetAmount`, backend queues a STOP command.
6. Duplicate STOP commands are ignored while a STOP command is still `QUEUED` or `SEND`.
7. When charger ACKs STOP, `CommandService.AckAsync`:
   - sets `EndAt`
   - marks charger `AVAILABLE`
   - creates or reuses the session invoice
   - changes session state to `BILLED`
   - pushes SignalR event `ReceiveSessionEnded`

## SignalR

Hub endpoint:

```text
/hubs/charging
```

Client must authenticate with JWT and subscribe to the session group:

```ts
await connection.invoke("SubscribeToSession", sessionId);
```

Existing telemetry event:

```ts
connection.on("ReceiveTelemetry", (data) => {
  // update charging screen
});
```

New session-ended event:

```ts
connection.on("ReceiveSessionEnded", (data) => {
  // navigate to payment or refresh CMS view
});
```

Payload shape:

```ts
type SessionEndedPayload = {
  sessionId: string;
  state: "BILLED";
  stopReason: "TARGET_AMOUNT_REACHED" | "MANUAL_STOP" | "UNKNOWN";
  finalCost: number;
  energyKwh: number;
  invoiceId: string;
  payableAmount: number;
  currency: "VND";
  endedAt: string;
  timestamp: string;
};
```

## Mobile Integration

On the charging screen:

```ts
connection.on("ReceiveSessionEnded", (data: SessionEndedPayload) => {
  navigation.replace("PaymentScreen", {
    sessionId: data.sessionId,
    invoiceId: data.invoiceId,
  });
});
```

Recommended fallback:

When the app reconnects, resumes from background, or opens an active charging screen, call session detail API:

```text
GET /api/charging-sessions/{sessionId}
```

If response state is `BILLED`, navigate to payment using `invoiceId`.

## CMS Integration

For a session detail page, CMS can use the same SignalR hub:

```ts
await connection.invoke("SubscribeToSession", sessionId);

connection.on("ReceiveSessionEnded", (data: SessionEndedPayload) => {
  // refresh invoice/session detail
  // show state BILLED and payment status
});
```

For dashboard/list pages, use API polling or refresh list data after receiving events for sessions currently open in the UI. The current hub groups are session-scoped, so CMS must subscribe to each session it wants realtime updates for.

## Important Notes

- Mobile must not decide that the session has ended only because `cost >= targetAmount`.
- The source of truth is the backend after charger ACKs STOP and the invoice exists.
- `ReceiveTelemetry` is for live charging values.
- `ReceiveSessionEnded` is for navigation/payment handoff.
