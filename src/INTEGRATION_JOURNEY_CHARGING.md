# Journey Charging — Mobile Integration Guide

Purpose: hướng dẫn tích hợp tính năng "Sạc theo hành trình" (Journey Charging) cho mobile app.

See implementation: [src/Backend.Api/Controllers/VehiclesController.cs](src/Backend.Api/Controllers/VehiclesController.cs#L1-L400) and DTOs: [src/Backend.Application/DTOs/Vehicles/VehicleDtos.cs](src/Backend.Application/DTOs/Vehicles/VehicleDtos.cs#L1-L220).

**Quick flow summary**
- **App gets route**: Use Google Maps Directions API to obtain route distance and polyline waypoints.
- **Decide which API to call**: If user is at a specific charger → call `/api/v1/chargers/{chargerId}/journey-calc`. If user is not at a charger and wants an on-route suggestion → call `/api/v1/journey-calc`. If you only have a vehicle and price estimate → call `/api/v1/vehicles/{vehicleId}/journey-calc`.
- **Show result**: Display `Message`, `NeedToChargeKwh`, `EstimatedChargeCost` and optionally `SuggestedStation` to the user.

**Important notes**
- **Authentication**: Endpoints under `/api/v1/journey-calc`, `/api/v1/chargers/{id}/journey-calc`, and `/api/v1/users/me/vehicle` require Authorization (JWT). The vehicle-by-id calc (`/api/v1/vehicles/{vehicleId}/journey-calc`) is public.
- **Vehicle selection**: For endpoints that use the user profile vehicle (`/api/v1/chargers/{id}/journey-calc` and `/api/v1/journey-calc`) the user must have selected a vehicle in profile. Use `PATCH /api/v1/users/me/vehicle` to set or clear it.

**Endpoints**

- **POST /api/v1/journey-calc**
  - Auth: Required
  - Purpose: User is NOT at a charger. App sends route waypoints; server finds the nearest AVAILABLE charger ON THE ROUTE and returns calculation + suggested station.
  - Request payload (JSON):

    {
      "distanceKm": 120.5,
      "currentBatteryPct": 30,
      "waypoints": [{ "lat": 10.1234, "lng": 106.1234 }, { "lat": 10.2345, "lng": 106.2345 }],
      "safetyBufferPct": 15
    }

  - Successful response (200) envelope: ApiResponse with `data` = `JourneyCalcResponse`.
    Example `data`:

    {
      "brand": "Nissan",
      "modelName": "Leaf",
      "batteryCapacityKwh": 40.0,
      "energyConsumptionKwhPerKm": 0.15,
      "distanceKm": 120.5,
      "currentBatteryPct": 30.0,
      "safetyBufferPct": 15.0,
      "requiredEnergyKwh": 22.58,
      "currentEnergyKwh": 12.0,
      "needToChargeKwh": 10.58,
      "estimatedChargeCost": 106000,
      "isEnoughToContinue": false,
      "message": "⚡ Bạn cần sạc thêm 10.6 kWh (~106,000 VND) để đến nơi an toàn với 15% pin dự phòng.",
      "suggestedStation": {
        "stationId": "<guid>",
        "stationName": "Station A",
        "stationAddress": "123 Đường A",
        "lat": 10.12,
        "lng": 106.12,
        "distanceFromRouteKm": 0.45,
        "chargerId": "<guid>",
        "chargerCode": "CHG-001",
        "chargerDisplayName": "Fast CHG-001",
        "pricePerKwh": 10000
      }
    }

  - Common error responses:
    - 400 Bad Request: invalid payload (`BAD_REQUEST`) or missing waypoints.
    - 400 CALC_ERROR: no available chargers on route or user has no vehicle selected.

- **POST /api/v1/chargers/{chargerId}/journey-calc**
  - Auth: Required
  - Purpose: User is AT a specific charger (or selecting a charger on map). App should call this with `distanceKm` (to destination) and battery % to compute whether to charge and cost at that charger's price.
  - Request payload (JSON):

    {
      "distanceKm": 50.0,
      "currentBatteryPct": 20,
      "safetyBufferPct": 15
    }

  - Successful response: same `JourneyCalcResponse` as above. `suggestedStation` will be null (because calc is tied to a specific charger).

  - Typical use: call this right after scanning or selecting a charger, to show the exact cost for charging here before starting a session.

- **POST /api/v1/vehicles/{vehicleId}/journey-calc**
  - Auth: Not required
  - Purpose: Quick estimate when user provides vehicle model and price per kWh (no user profile needed).
  - Request payload (JSON):

    {
      "distanceKm": 80.0,
      "currentBatteryPct": 40,
      "pricePerKwh": 12000,
      "safetyBufferPct": 15
    }

  - Response: `JourneyCalcResponse` (no suggestedStation because price supplied directly).

- **PATCH /api/v1/users/me/vehicle**
  - Auth: Required
  - Purpose: Set or clear the user's favorite vehicle in profile. Send `null` to clear.
  - Request payload (JSON): `{ "vehicleModelId": "<guid>" }` or `{ "vehicleModelId": null }`
  - Response: ApiResponse with message success.

**Integration flows & cases (detailed)**

- **Case A — User NOT near a station, chooses "Charge on route"**
  1. App requests route from Google Maps Directions API → receives `distance` and list of `waypoints` (polyline decoded).
  2. Call `POST /api/v1/journey-calc` with `distanceKm`, `currentBatteryPct`, `waypoints` and optional `safetyBufferPct`.
  3. Server finds nearest AVAILABLE charger along the route and returns `suggestedStation` + `JourneyCalcResponse`.
  4. App shows suggested station, distance-from-route, estimated cost and `NeedToChargeKwh`. Provide actions: `Navigate`, `Reserve/Book`, `View Other Stations`.

- **Case B — User is MOVING (on-route) and chooses "Charge on route"**
  - Behavior: call `POST /api/v1/journey-calc` periodically or on route changes (e.g., every 3–5 minutes, or when user deviates > X meters).
  - Use latest `currentBatteryPct` and updated `waypoints` from Maps.
  - If `NeedToChargeKwh` becomes > 0 and `SuggestedStation` differs from previous, notify user and offer quick navigation.

- **Case C — User is AT a charger and wants to calculate**
  1. App calls `POST /api/v1/chargers/{chargerId}/journey-calc` with current battery and destination distance.
  2. Response indicates whether charging here is necessary and the `EstimatedChargeCost`.
  3. If `NeedToChargeKwh` > 0, show `Start Charging` / `Book` actions.

- **Case D — Battery not enough to reach destination**
  - Current implementation:
    - Server computes `NeedToChargeKwh` for the full trip and returns `SuggestedStation` on route (if using `/api/v1/journey-calc`). It does NOT currently verify whether user can physically reach that suggested station given current battery.
  - Recommended enhancement (server-side): implement reachability check and fallback logic:
    - Simulate travel along waypoints in order, accumulate distance and consumption; find the first charger along route whose distance from current location <= reachable range (currentEnergyKwh / consumptionRate). If none found, expand search to nearby stations (within N km) and return the nearest reachable station and a flag `reachable: true/false`.
    - Add endpoint: `POST /api/v1/journey-calc/reachable` (Auth required)
      - Request: same as `/api/v1/journey-calc` plus optional `maxDetourKm`.
      - Response: list of candidate stations with `isReachableFromCurrentBattery` and `distanceFromCurrentKm`.

  - Mobile UX recommendation: if server reports destination not reachable, immediately present the nearest *reachable* station with a clear message "Bạn cần tới trạm này trước để sạc X kWh (≈ Y VND)", và cung cấp navigation.

**Example error flows and app behavior**
- If response `Success=false` and `ErrorCode=NOT_FOUND` → show friendly message and offer `Retry` hoặc `Change Vehicle`.
- If `ErrorCode=BAD_REQUEST` → validate client payload and ensure `waypoints` present.
- If `ErrorCode=CALC_ERROR` → no available chargers or internal calc failed — show fallback to `Find Nearby Chargers` UI and allow manual selection.

**Suggested mobile UI elements to implement**
- Compact card showing: `Message`, `NeedToChargeKwh`, `EstimatedChargeCost`, `SuggestedStation.name` và `distanceFromRouteKm`.
- Buttons: `Navigate`, `Reserve`, `Show alternatives`.
- Background polling strategy: run calc on route updates or battery updates; debounce to avoid spamming.

**Notes for developers**
- Server envelope: responses come as `ApiResponse` (see [src/Backend.Application/DTOs/Common/ApiResponse.cs](src/Backend.Application/DTOs/Common/ApiResponse.cs#L1-L120)). Check `Success`, `Message`, `Data`, `ErrorCode`.
- DTO shapes are defined in [src/Backend.Application/DTOs/Vehicles/VehicleDtos.cs](src/Backend.Application/DTOs/Vehicles/VehicleDtos.cs#L1-L220).

If you want, I can:
- Add the `reachable` endpoint and example server logic (code patch).
- Produce ready-to-copy example functions for the mobile app (Android/iOS) to call these endpoints and handle responses.
