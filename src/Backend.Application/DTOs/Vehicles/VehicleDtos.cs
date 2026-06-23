namespace Backend.Application.DTOs.Vehicles;

// ========================
// VEHICLE MODEL
// ========================

public record VehicleModelResponse(
    Guid Id,
    string Brand,
    string ModelName,
    double BatteryCapacityKwh,
    double EnergyConsumptionKwhPerKm,
    string? ImageUrl,
    bool IsActive
);

/// <summary>Yêu cầu tạo một mẫu xe mới.</summary>
public record CreateVehicleModelRequest(
    string Brand,
    string ModelName,
    double BatteryCapacityKwh,
    double EnergyConsumptionKwhPerKm,
    string? ImageUrl = null,
    bool IsActive = true
);

/// <summary>Yêu cầu cập nhật thông tin mẫu xe.</summary>
public record UpdateVehicleModelRequest(
    string Brand,
    string ModelName,
    double BatteryCapacityKwh,
    double EnergyConsumptionKwhPerKm,
    string? ImageUrl = null,
    bool? IsActive = null
);

// ========================
// PATCH USER VEHICLE
// ========================

/// <summary>Chọn hoặc xóa xe trong profile (null = bỏ chọn xe)</summary>
public record UpdateMyVehicleRequest(
    Guid? VehicleModelId
);

// ========================
// JOURNEY CALCULATION
// ========================

/// <summary>Tính lượng điện cần sạc cho một hành trình</summary>
public record JourneyCalcRequest(
    double DistanceKm,          // Khoảng cách hành trình (km) – lấy từ Google Maps
    double CurrentBatteryPct,   // % pin hiện tại (0–100)
    double SafetyBufferPct = 15 // % pin an toàn tối thiểu khi đến nơi (mặc định 15%)
);

/// <summary>
/// Tọa độ một điểm trên tuyến đường (waypoint từ Google Maps Directions API).
/// </summary>
public record RouteWaypoint(double Lat, double Lng);

/// <summary>
/// Yêu cầu tính hành trình khi chưa ở trạm sạc.
/// Gửi kèm danh sách waypoints dọc tuyến đường (từ Google Maps) để tìm trạm gần nhất.
/// </summary>
public record JourneyCalcOnRouteRequest(
    double DistanceKm,
    double CurrentBatteryPct,
    /// <summary>Danh sách tọa độ dọc tuyến đường (polyline points từ Google Maps)</summary>
    List<RouteWaypoint> Waypoints,
    double SafetyBufferPct = 15
);

/// <summary>Thông tin trạm sạc được gợi ý gần nhất trên tuyến đường.</summary>
public record NearestStationSuggestion(
    Guid StationId,
    string StationName,
    string StationAddress,
    decimal Lat,
    decimal Lng,
    /// <summary>Khoảng cách từ điểm gần nhất trên tuyến đường đến trạm (km)</summary>
    double DistanceFromRouteKm,
    /// <summary>Khoảng cách dự kiến dọc tuyến đường từ điểm xuất phát tới trạm (km)</summary>
    double RouteDistanceKm,
    Guid ChargerId,
    string ChargerCode,
    string? ChargerDisplayName,
    decimal PricePerKwh,
    bool IsReachable
);

public record JourneyCalcResponse(
    // Thông tin xe
    string Brand,
    string ModelName,
    double BatteryCapacityKwh,
    double EnergyConsumptionKwhPerKm,

    // Hành trình
    double DistanceKm,
    double CurrentBatteryPct,
    double SafetyBufferPct,

    // Kết quả tính toán
    double RequiredEnergyKwh,       // Năng lượng cần cho hành trình
    double CurrentEnergyKwh,        // Năng lượng hiện có trong pin
    double NeedToChargeKwh,         // Cần sạc thêm bao nhiêu kWh (0 nếu đủ)
    decimal EstimatedChargeCost,    // Chi phí ước tính (VND) tại trụ hiện tại
    bool IsEnoughToContinue,        // true = đủ pin, không cần sạc
    string Message,                 // Thông điệp hiển thị cho người dùng
    double CurrentTravelDistanceKm, // Khoảng cách có thể di chuyển với pin hiện tại (km)
    double TravelDistanceWithSafetyBufferKm, // Khoảng cách có thể di chuyển khi giữ buffer an toàn (km)
    bool IsStationReachable,        // Có trạm sạc gợi ý reachable trên tuyến đường hay không

    /// <summary>
    /// Trạm sạc gợi ý gần nhất trên tuyến đường.
    /// Null khi user đang ở trạm cụ thể (endpoint /chargers/{id}/journey-calc).
    /// </summary>
    NearestStationSuggestion? SuggestedStation = null
);
