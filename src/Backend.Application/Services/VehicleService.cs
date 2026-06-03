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

    public async Task<IReadOnlyList<VehicleModelResponse>> GetAllVehiclesAsync(CancellationToken ct)
    {
        var vehicles = await _vehicleRepo.GetAllActiveAsync(ct);
        return vehicles.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<VehicleModelResponse>> GetByBrandAsync(string brand, CancellationToken ct)
    {
        var vehicles = await _vehicleRepo.GetByBrandAsync(brand, ct);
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

        // Tìm kiếm trạm sạc khả dụng (AVAILABLE) trước
        var chargers = await _chargerRepo.GetAllAvailableWithStationAsync(ct);
        var (nearest, distFromRoute) = FindNearestChargerOnRoute(chargers, req.Waypoints);
        bool hasNoAvailableChargers = false;

        // Nếu không tìm thấy trạm sạc nào khả dụng trên tuyến đường, tìm kiếm trạm sạc bất kỳ (fallback)
        if (nearest == null)
        {
            var allChargers = await _chargerRepo.GetAllWithStationAsync(ct);
            (nearest, distFromRoute) = FindNearestChargerOnRoute(allChargers, req.Waypoints);
            hasNoAvailableChargers = true;
        }

        if (nearest == null)
            throw new InvalidOperationException("Không tìm thấy trạm sạc phù hợp trên tuyến đường.");

        var suggestion = new NearestStationSuggestion(
            StationId: nearest.StationId,
            StationName: nearest.Station.Name,
            StationAddress: nearest.Station.Address,
            Lat: nearest.Station.Lat!.Value,
            Lng: nearest.Station.Lng!.Value,
            DistanceFromRouteKm: Math.Round(distFromRoute, 2),
            ChargerId: nearest.Id,
            ChargerCode: nearest.ChargerCode,
            ChargerDisplayName: nearest.DisplayName,
            PricePerKwh: nearest.PricePerKwh
        );

        var calcReq = new JourneyCalcRequest(req.DistanceKm, req.CurrentBatteryPct, req.SafetyBufferPct);
        return Compute(vehicle, nearest.PricePerKwh, calcReq, suggestion, hasNoAvailableChargers);
    }

    // =============================================
    // HELPER: Tìm charger gần nhất trên tuyến đường
    // =============================================

    /// <summary>
    /// Với mỗi charger, tính khoảng cách nhỏ nhất từ charger đến bất kỳ segment nào
    /// trên tuyến đường (polyline). Trả về charger gần nhất và khoảng cách đó (km).
    /// </summary>
    private static (Charger? charger, double distKm) FindNearestChargerOnRoute(
        IReadOnlyList<Charger> chargers,
        List<RouteWaypoint> waypoints)
    {
        Charger? best = null;
        double bestDist = double.MaxValue;

        foreach (var charger in chargers)
        {
            double cLat = (double)charger.Station.Lat!.Value;
            double cLng = (double)charger.Station.Lng!.Value;

            double minDist = double.MaxValue;

            // Tính khoảng cách từ charger đến từng điểm waypoint
            // (xấp xỉ đủ dùng cho bài toán này – không cần projection lên segment)
            foreach (var wp in waypoints)
            {
                double d = HaversineKm(cLat, cLng, wp.Lat, wp.Lng);
                if (d < minDist) minDist = d;
            }

            if (minDist < bestDist)
            {
                bestDist = minDist;
                best = charger;
            }
        }

        return (best, bestDist);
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
        bool hasNoAvailableChargers = false)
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
            SuggestedStation: suggestedStation
        );
    }

    private static VehicleModelResponse Map(VehicleModel v) => new(
        v.Id,
        v.Brand,
        v.ModelName,
        v.BatteryCapacityKwh,
        v.EnergyConsumptionKwhPerKm,
        v.ImageUrl
    );
}
