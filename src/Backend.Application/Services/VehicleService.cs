using Backend.Application.DTOs.Vehicles;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace Backend.Application.Services;

/// <summary>
/// Service xử lý nghiệp vụ xe điện và tính toán hành trình thông minh.
/// </summary>
public class VehicleService
{
    private readonly IVehicleModelRepository _vehicleRepo;
    private readonly IUserRepository _userRepo;
    private readonly IChargerRepository _chargerRepo;
    private readonly ImageStorageService _images;

    public VehicleService(
        IVehicleModelRepository vehicleRepo,
        IUserRepository userRepo,
        IChargerRepository chargerRepo,
        ImageStorageService images)
    {
        _vehicleRepo = vehicleRepo;
        _userRepo = userRepo;
        _chargerRepo = chargerRepo;
        _images = images;
    }

    // =============================================
    // 1. DANH SÁCH XE (Public – không cần đăng nhập)
    // =============================================

    public async Task<IReadOnlyList<VehicleModelResponse>> GetAllVehiclesAsync(bool includeInactive, CancellationToken ct)
    {
        var vehicles = await _vehicleRepo.GetAllAsync(includeInactive, ct);
        return vehicles.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<VehicleModelResponse>> GetByBrandAsync(string brand, bool includeInactive, CancellationToken ct)
    {
        var vehicles = await _vehicleRepo.GetByBrandAsync(brand, includeInactive, ct);
        return vehicles.Select(Map).ToList();
    }

    public async Task<VehicleModelResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var vehicle = await _vehicleRepo.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Mẫu xe không tồn tại.");
        return Map(vehicle);
    }

    public async Task<VehicleModelResponse> CreateVehicleAsync(
        CreateVehicleModelRequest req,
        CancellationToken ct)
    {
        ValidateVehicleRequest(req.Brand, req.ModelName, req.BatteryCapacityKwh, req.EnergyConsumptionKwhPerKm);

        var existing = await _vehicleRepo.GetByBrandAndModelNameAsync(req.Brand.Trim(), req.ModelName.Trim(), ct);
        if (existing != null)
        {
            if (existing.IsActive)
            {
                throw new ArgumentException("Mẫu xe này đã tồn tại trong hệ thống.");
            }
            else
            {
                // Reactivate and update specifications
                existing.BatteryCapacityKwh = req.BatteryCapacityKwh;
                existing.EnergyConsumptionKwhPerKm = req.EnergyConsumptionKwhPerKm;
                existing.ImageUrl = string.IsNullOrWhiteSpace(req.ImageUrl) ? null : req.ImageUrl.Trim();
                existing.IsActive = req.IsActive;

                await _vehicleRepo.SaveChangesAsync(ct);
                return Map(existing);
            }
        }

        var model = new VehicleModel
        {
            Id = Guid.NewGuid(),
            Brand = req.Brand.Trim(),
            ModelName = req.ModelName.Trim(),
            BatteryCapacityKwh = req.BatteryCapacityKwh,
            EnergyConsumptionKwhPerKm = req.EnergyConsumptionKwhPerKm,
            ImageUrl = string.IsNullOrWhiteSpace(req.ImageUrl) ? null : req.ImageUrl.Trim(),
            IsActive = req.IsActive
        };

        await _vehicleRepo.AddAsync(model, ct);
        await _vehicleRepo.SaveChangesAsync(ct);
        return Map(model);
    }

    public async Task<VehicleModelResponse> UpdateVehicleAsync(
        Guid id,
        UpdateVehicleModelRequest req,
        CancellationToken ct)
    {
        ValidateVehicleRequest(req.Brand, req.ModelName, req.BatteryCapacityKwh, req.EnergyConsumptionKwhPerKm);

        var vehicle = await _vehicleRepo.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Mẫu xe không tồn tại.");

        vehicle.Brand = req.Brand.Trim();
        vehicle.ModelName = req.ModelName.Trim();
        vehicle.BatteryCapacityKwh = req.BatteryCapacityKwh;
        vehicle.EnergyConsumptionKwhPerKm = req.EnergyConsumptionKwhPerKm;
        vehicle.ImageUrl = string.IsNullOrWhiteSpace(req.ImageUrl) ? null : req.ImageUrl.Trim();

        if (req.IsActive.HasValue)
            vehicle.IsActive = req.IsActive.Value;

        await _vehicleRepo.SaveChangesAsync(ct);
        return Map(vehicle);
    }

    public async Task<VehicleModelResponse> UpdateVehicleImageUrlAsync(
        Guid id,
        string imageUrl,
        CancellationToken ct)
    {
        var vehicle = await _vehicleRepo.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Mẫu xe không tồn tại.");

        vehicle.ImageUrl = imageUrl;
        await _vehicleRepo.SaveChangesAsync(ct);
        return Map(vehicle);
    }

    public async Task<VehicleModelResponse> UploadVehicleImageAsync(
        Guid id,
        IFormFile file,
        CancellationToken ct)
    {
        var vehicle = await _vehicleRepo.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Mẫu xe không tồn tại.");

        var oldImageUrl = vehicle.ImageUrl;
        var imageUrl = await _images.UploadImageAsync(file, "vehicles", $"vehicle-{id}", ct);

        vehicle.ImageUrl = imageUrl;
        await _vehicleRepo.SaveChangesAsync(ct);
        await _images.DeleteImageByUrlAsync(oldImageUrl, ct);

        return Map(vehicle);
    }

    public async Task<VehicleModelResponse> RemoveVehicleImageAsync(Guid id, CancellationToken ct)
    {
        var vehicle = await _vehicleRepo.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Mẫu xe không tồn tại.");

        var oldImageUrl = vehicle.ImageUrl;
        vehicle.ImageUrl = null;
        await _vehicleRepo.SaveChangesAsync(ct);
        await _images.DeleteImageByUrlAsync(oldImageUrl, ct);

        return Map(vehicle);
    }

    public async Task<string> DeleteVehicleAsync(Guid id, CancellationToken ct)
    {
        var vehicle = await _vehicleRepo.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Mẫu xe không tồn tại.");

        vehicle.IsActive = false;
        await _vehicleRepo.SaveChangesAsync(ct);
        return "Đã xóa mẫu xe thành công.";
    }

    private static void ValidateVehicleRequest(string brand, string modelName, double batteryCapacityKwh, double energyConsumptionKwhPerKm)
    {
        if (string.IsNullOrWhiteSpace(brand))
            throw new ArgumentException("Brand không được để trống.");
        if (string.IsNullOrWhiteSpace(modelName))
            throw new ArgumentException("ModelName không được để trống.");
        if (batteryCapacityKwh <= 0)
            throw new ArgumentException("BatteryCapacityKwh phải lớn hơn 0.");
        if (energyConsumptionKwhPerKm <= 0)
            throw new ArgumentException("EnergyConsumptionKwhPerKm phải lớn hơn 0.");
    }

    // =============================================
    // 2. CẬP NHẬT XE CỦA USER (PATCH)
    // =============================================

    /// <summary>
    /// Lưu hoặc xóa xe yêu thích của người dùng.
    /// Truyền null VehicleModelId để bỏ chọn xe.
    /// </summary>
    public async Task<string> UpdateMyVehicleAsync(
        Guid userId,
        UpdateMyVehicleRequest req,
        CancellationToken ct)
    {
        var user = await _userRepo.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("Người dùng không tồn tại.");

        if (req.VehicleModelId.HasValue)
        {
            if (!await _vehicleRepo.ExistsByIdAsync(req.VehicleModelId.Value, ct))
                throw new InvalidOperationException("Mẫu xe không tồn tại.");

            user.VehicleModelId = req.VehicleModelId.Value;
            await _userRepo.SaveChangesAsync(ct);
            return "Đã cập nhật xe thành công.";
        }
        else
        {
            user.VehicleModelId = null;
            await _userRepo.SaveChangesAsync(ct);
            return "Đã bỏ chọn xe.";
        }
    }

    // =============================================
    // 3. TÍNH TOÁN HÀNH TRÌNH THÔNG MINH
    // =============================================

    /// <summary>
    /// Tính lượng điện / chi phí cần sạc để đến điểm đến.
    /// Khoảng cách truyền vào từ Google Maps API trên App.
    /// </summary>
    public async Task<JourneyCalcResponse> CalculateJourneyAsync(
        Guid userId,
        Guid chargerId,
        JourneyCalcRequest req,
        CancellationToken ct)
    {
        // Lấy thông tin xe của user
        var user = await _userRepo.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("Người dùng không tồn tại.");

        if (!user.VehicleModelId.HasValue)
            throw new InvalidOperationException("Bạn chưa chọn xe. Vui lòng cập nhật xe trong hồ sơ cá nhân.");

        var vehicle = await _vehicleRepo.FindByIdAsync(user.VehicleModelId.Value, ct)
            ?? throw new InvalidOperationException("Thông tin xe không còn tồn tại.");

        // Lấy giá kWh tại trụ sạc hiện tại
        var charger = await _chargerRepo.FindByIdAsync(chargerId, ct)
            ?? throw new InvalidOperationException("Trụ sạc không tồn tại.");

        bool hasNoAvailableChargers = charger.Status != ChargerStatus.AVAILABLE;

        return Compute(vehicle, charger.PricePerKwh, req, null, hasNoAvailableChargers);
    }

    /// <summary>
    /// Tính hành trình chỉ từ VehicleModelId + giá điện (dùng khi chưa ở trạm cụ thể).
    /// </summary>
    public async Task<JourneyCalcResponse> CalculateJourneyByVehicleAsync(
        Guid vehicleModelId,
        decimal pricePerKwh,
        JourneyCalcRequest req,
        CancellationToken ct)
    {
        var vehicle = await _vehicleRepo.FindByIdAsync(vehicleModelId, ct)
            ?? throw new InvalidOperationException("Mẫu xe không tồn tại.");

        return Compute(vehicle, pricePerKwh, req);
    }

    /// <summary>
    /// Tính hành trình khi người dùng CHƯA ở trạm sạc.
    /// Tìm trạm sạc AVAILABLE gần nhất trên tuyến đường (theo waypoints từ Google Maps),
    /// rồi tính toán hành trình với giá của trạm đó và trả về gợi ý trạm.
    /// </summary>
    public async Task<JourneyCalcResponse> CalculateJourneyOnRouteAsync(
        Guid userId,
        JourneyCalcOnRouteRequest req,
        CancellationToken ct)
    {
        if (req.Waypoints == null || req.Waypoints.Count == 0)
            throw new ArgumentException("Cần ít nhất một waypoint trên tuyến đường.");

        // Lấy thông tin xe của user
        var user = await _userRepo.FindByIdAsync(userId, ct)
            ?? throw new InvalidOperationException("Người dùng không tồn tại.");

        if (!user.VehicleModelId.HasValue)
            throw new InvalidOperationException("Bạn chưa chọn xe. Vui lòng cập nhật xe trong hồ sơ cá nhân.");

        var vehicle = await _vehicleRepo.FindByIdAsync(user.VehicleModelId.Value, ct)
            ?? throw new InvalidOperationException("Thông tin xe không còn tồn tại.");

        double currentEnergyKwh = vehicle.BatteryCapacityKwh * req.CurrentBatteryPct / 100.0;
        double maxTravelKm = currentEnergyKwh / vehicle.EnergyConsumptionKwhPerKm;
        const double maxOffRouteKm = 5.0;

        var chargers = await _chargerRepo.GetAllWithStationAsync(ct);
        var (nearest, routeDistanceKm, distFromRoute) = FindReachableChargerOnRoute(chargers, req.Waypoints, maxTravelKm, maxOffRouteKm);

        var calcReq = new JourneyCalcRequest(req.DistanceKm, req.CurrentBatteryPct, req.SafetyBufferPct);
        var baseResponse = Compute(vehicle, 0, calcReq, null, false, false);

        bool shouldSuggestStation = !baseResponse.IsEnoughToContinue && nearest != null;
        NearestStationSuggestion? suggestion = null;
        if (shouldSuggestStation)
        {
            suggestion = new NearestStationSuggestion(
                StationId: nearest!.StationId,
                StationName: nearest.Station.Name,
                StationAddress: nearest.Station.Address,
                Lat: nearest.Station.Lat!.Value,
                Lng: nearest.Station.Lng!.Value,
                DistanceFromRouteKm: Math.Round(distFromRoute, 2),
                RouteDistanceKm: Math.Round(routeDistanceKm, 2),
                ChargerId: nearest.Id,
                ChargerCode: nearest.ChargerCode,
                ChargerDisplayName: nearest.DisplayName,
                PricePerKwh: nearest.PricePerKwh,
                IsReachable: true
            );
        }

        var response = Compute(vehicle, suggestion?.PricePerKwh ?? 0, calcReq, suggestion, false, shouldSuggestStation);

        // Tính pin còn lại sau khi đến đích
        double batteryKwh = vehicle.BatteryCapacityKwh;
        double consumptionRate = vehicle.EnergyConsumptionKwhPerKm;
        double energyUsedForTrip = req.DistanceKm * consumptionRate;
        double remainingEnergyAfterTrip = currentEnergyKwh - energyUsedForTrip;
        double remainingBatteryPctAfterTrip = Math.Max(0, remainingEnergyAfterTrip / batteryKwh * 100.0);

        string message;

        if (response.IsEnoughToContinue)
        {
            // ✅ Đủ pin để đi đến đích
            message = $"Pin hiện tại đủ để di chuyển đến điểm cuối. Quãng đường xe có thể đi được với {req.CurrentBatteryPct}% là {response.CurrentTravelDistanceKm:F0} km. Sau khi đến đích số pin sẽ còn lại: {remainingBatteryPctAfterTrip:F0}%.";

            if (suggestion != null)
            {
                message += $" Gợi ý trạm sạc nếu bạn cần sạc pin: {suggestion.StationName}, lệch lộ trình {suggestion.DistanceFromRouteKm:F2} km.";
            }
        }
        else if (req.CurrentBatteryPct == 0)
        {
            // ⚠️ Pin trống - không thể di chuyển
            message = "Pin hiện tại là 0%. Xe không thể di chuyển.";

            if (suggestion != null)
            {
                message += $" Trạm sạc gần nhất: {suggestion.StationName}, cách vị trí hiện tại {suggestion.DistanceFromRouteKm:F2} km. Vui lòng sạc pin ngay.";
            }
            else
            {
                message += " Vui lòng gọi cứu hộ.";
            }
        }
        else
        {
            // ❌ Không đủ pin để đi đến đích
            message = $"Pin hiện tại có thể đủ để di chuyển đến điểm cuối (mà không có dự phòng). Quãng đường xe có thể đi là: {response.CurrentTravelDistanceKm:F0} km. Quãng đường cần di chuyển: {req.DistanceKm:F2} km. Tuy nhiên chúng tôi tính toán đã giữ {req.SafetyBufferPct}% dự phòng đảm bảo an toàn cho người dùng, do đó xe không đủ pin để di chuyển đến điểm cuối.";

            if (suggestion != null)
            {
                message += $" Gợi ý trạm sạc: {suggestion!.StationName}, lệch khỏi lộ trình {suggestion.DistanceFromRouteKm:F2} km.";
            }
            else
            {
                message += " Không tìm được trạm sạc nào xung quanh mà bạn có thể di chuyển đến. Vui lòng gọi cứu hộ.";
            }
        }

        response = response with { Message = message };

        return response;
    }

    // =============================================
    // HELPER: Tìm charger reachable trên tuyến đường
    // =============================================

    private static (Charger? charger, double routeDistanceKm, double distFromRouteKm) FindReachableChargerOnRoute(
        IReadOnlyList<Charger> chargers,
        List<RouteWaypoint> waypoints,
        double maxTravelKm,
        double maxOffRouteKm)
    {
        if (waypoints.Count == 0)
            return (null, 0, 0);

        var cumulativeDistances = new double[waypoints.Count];
        for (int i = 1; i < waypoints.Count; i++)
        {
            cumulativeDistances[i] = cumulativeDistances[i - 1]
                + HaversineKm(waypoints[i - 1].Lat, waypoints[i - 1].Lng, waypoints[i].Lat, waypoints[i].Lng);
        }

        // Chia charger thành 2 nhóm: có trụ sẵn sàng/bận vs không
        Charger? bestWithReadySlot = null;
        double bestReadyRouteDistance = double.MaxValue;
        double bestReadyOffRouteDistance = double.MaxValue;

        Charger? bestWithoutReadySlot = null;
        double bestOtherRouteDistance = double.MaxValue;
        double bestOtherOffRouteDistance = double.MaxValue;

        foreach (var charger in chargers)
        {
            // Lọc: Station phải ACTIVE, nếu không bỏ qua
            if (charger.Station.Status != StationStatus.ACTIVE)
                continue;

            double cLat = (double)charger.Station.Lat!.Value;
            double cLng = (double)charger.Station.Lng!.Value;
            double minDist = double.MaxValue;
            int nearestIndex = 0;

            for (int i = 0; i < waypoints.Count; i++)
            {
                var wp = waypoints[i];
                double d = HaversineKm(cLat, cLng, wp.Lat, wp.Lng);
                if (d < minDist)
                {
                    minDist = d;
                    nearestIndex = i;
                }
            }

            double routeDistance = cumulativeDistances[nearestIndex];
            if (routeDistance > maxTravelKm || minDist > maxOffRouteKm)
                continue;

            // Phân loại: trụ sạc có sẵn sàng/bận hay không
            bool hasReadySlot = charger.Status == ChargerStatus.AVAILABLE || charger.Status == ChargerStatus.OCCUPIED;

            if (hasReadySlot)
            {
                if (routeDistance < bestReadyRouteDistance
                    || (Math.Abs(routeDistance - bestReadyRouteDistance) < 1e-6 && minDist < bestReadyOffRouteDistance))
                {
                    bestWithReadySlot = charger;
                    bestReadyRouteDistance = routeDistance;
                    bestReadyOffRouteDistance = minDist;
                }
            }
            else
            {
                if (routeDistance < bestOtherRouteDistance
                    || (Math.Abs(routeDistance - bestOtherRouteDistance) < 1e-6 && minDist < bestOtherOffRouteDistance))
                {
                    bestWithoutReadySlot = charger;
                    bestOtherRouteDistance = routeDistance;
                    bestOtherOffRouteDistance = minDist;
                }
            }
        }

        // Ưu tiên charger có trụ sẵn sàng/bận, nếu không có mới dùng charger khác
        var best = bestWithReadySlot ?? bestWithoutReadySlot;
        var (bestRoute, bestOffRoute) = bestWithReadySlot != null
            ? (bestReadyRouteDistance, bestReadyOffRouteDistance)
            : (bestOtherRouteDistance, bestOtherOffRouteDistance);

        return best == null
            ? (null, 0, 0)
            : (best, bestRoute, bestOffRoute);
    }

    /// <summary>Haversine formula – khoảng cách đường chim bay giữa 2 tọa độ (km).</summary>
    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0; // bán kính Trái Đất (km)
        double dLat = (lat2 - lat1) * Math.PI / 180.0;
        double dLon = (lon2 - lon1) * Math.PI / 180.0;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                 + Math.Cos(lat1 * Math.PI / 180.0) * Math.Cos(lat2 * Math.PI / 180.0)
                 * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static JourneyCalcResponse Compute(
        VehicleModel vehicle,
        decimal pricePerKwh,
        JourneyCalcRequest req,
        NearestStationSuggestion? suggestedStation = null,
        bool hasNoAvailableChargers = false,
        bool isStationReachable = false)
    {
        if (req.DistanceKm <= 0)
            throw new ArgumentException("Khoảng cách phải lớn hơn 0.");
        if (req.CurrentBatteryPct < 0 || req.CurrentBatteryPct > 100)
            throw new ArgumentException("% pin hiện tại phải từ 0 đến 100.");

        double batteryKwh = vehicle.BatteryCapacityKwh;
        double consumptionRate = vehicle.EnergyConsumptionKwhPerKm; // kWh/km

        // Năng lượng hiện có trong pin
        double currentEnergyKwh = batteryKwh * req.CurrentBatteryPct / 100.0;

        // Năng lượng cần cho hành trình (bao gồm buffer an toàn)
        double energyForTrip = req.DistanceKm * consumptionRate;
        double safetyBuffer = batteryKwh * req.SafetyBufferPct / 100.0;
        double requiredEnergy = energyForTrip + safetyBuffer;

        // Cần sạc thêm bao nhiêu?
        double needToCharge = Math.Max(0, requiredEnergy - currentEnergyKwh);
        bool isEnough = needToCharge == 0;

        // Chi phí ước tính
        decimal chargeCost = Math.Round((decimal)needToCharge * pricePerKwh, 0);

        double currentTravelDistanceKm = currentEnergyKwh / consumptionRate;
        double travelDistanceWithSafetyBufferKm = Math.Max(0, (currentEnergyKwh - safetyBuffer) / consumptionRate);

        // Xây dựng message thân thiện
        string message;
        if (isEnough)
        {
            double remainingAfterTrip = currentEnergyKwh - energyForTrip;
            double remainingPct = remainingAfterTrip / batteryKwh * 100.0;
            message = $"Pin hiện tại đủ để đi {req.DistanceKm:F0} km. Sau hành trình còn khoảng {remainingPct:F0}% pin.";
        }
        else
        {
            message = $"Bạn cần sạc thêm {needToCharge:F1} kWh (~{chargeCost:N0} VND) để đến nơi an toàn với {req.SafetyBufferPct}% pin dự phòng.";
        }

        if (hasNoAvailableChargers)
        {
            message += " (Hiện tại không có trụ sạc nào sẵn sàng)";
        }

        return new JourneyCalcResponse(
            Brand: vehicle.Brand,
            ModelName: vehicle.ModelName,
            BatteryCapacityKwh: batteryKwh,
            EnergyConsumptionKwhPerKm: consumptionRate,
            DistanceKm: req.DistanceKm,
            CurrentBatteryPct: req.CurrentBatteryPct,
            SafetyBufferPct: req.SafetyBufferPct,
            RequiredEnergyKwh: Math.Round(requiredEnergy, 2),
            CurrentEnergyKwh: Math.Round(currentEnergyKwh, 2),
            NeedToChargeKwh: Math.Round(needToCharge, 2),
            EstimatedChargeCost: chargeCost,
            IsEnoughToContinue: isEnough,
            Message: message,
            CurrentTravelDistanceKm: Math.Round(currentTravelDistanceKm, 2),
            TravelDistanceWithSafetyBufferKm: Math.Round(travelDistanceWithSafetyBufferKm, 2),
            IsStationReachable: isStationReachable,
            SuggestedStation: suggestedStation
        );
    }

    private static VehicleModelResponse Map(VehicleModel v) => new(
        v.Id,
        v.Brand,
        v.ModelName,
        v.BatteryCapacityKwh,
        v.EnergyConsumptionKwhPerKm,
        v.ImageUrl,
        v.IsActive
    );
}
