using Backend.Application.DTOs.Stations;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class StationService
{
    private readonly IStationRepository _stations;

    public StationService(IStationRepository stations) => _stations = stations;

    public async Task<PagedResult<StationListItem>> ListAsync(
        string? search,
        StationStatus? status,
        bool onlyAvailable,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (stations, total) = await _stations.SearchAsync(search, status, onlyAvailable, page, pageSize, ct);

        var items = stations.Select(MapList).ToList();

        var finalPage = page <= 0 ? 1 : page;
        var finalPageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);
        return new PagedResult<StationListItem>(finalPage, finalPageSize, total, items);
    }

    public async Task<StationDetailResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var station = await _stations.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Station khong ton tai.");

        return MapDetail(station);
    }

    public async Task<StationDetailResponse> CreateAsync(CreateStationRequest req, CancellationToken ct)
    {
        ValidateCreate(req);

        var station = new Station
        {
            Id = Guid.NewGuid(),
            Name = req.Name.Trim(),
            Address = req.Address.Trim(),
            Lat = req.Lat,
            Lng = req.Lng,
            Status = StationStatus.ACTIVE
        };

        await _stations.AddAsync(station, ct);
        await _stations.SaveChangesAsync(ct);

        return MapDetail(station);
    }

    public async Task<StationDetailResponse> UpdateAsync(Guid id, UpdateStationRequest req, CancellationToken ct)
    {
        var station = await _stations.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Station khong ton tai.");

        if (req.Name is not null)
        {
            if (string.IsNullOrWhiteSpace(req.Name))
                throw new InvalidOperationException("Name khong duoc rong.");
            station.Name = req.Name.Trim();
        }

        if (req.Address is not null)
        {
            if (string.IsNullOrWhiteSpace(req.Address))
                throw new InvalidOperationException("Address khong duoc rong.");
            station.Address = req.Address.Trim();
        }

        station.Lat = req.Lat;
        station.Lng = req.Lng;

        await _stations.SaveChangesAsync(ct);

        return MapDetail(station);
    }

    public async Task UpdateStatusAsync(Guid id, UpdateStationStatusRequest req, CancellationToken ct)
    {
        var station = await _stations.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Station khong ton tai.");

        station.Status = req.Status;
        await _stations.SaveChangesAsync(ct);
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken ct)
    {
        var station = await _stations.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Station khong ton tai.");

        station.Status = StationStatus.INACTIVE;
        await _stations.SaveChangesAsync(ct);
    }

    private static StationListItem MapList(Station x) =>
        new(
            x.Id,
            x.Name,
            x.Address,
            x.Lat,
            x.Lng,
            x.Status,
            x.Chargers.Count,
            x.Chargers.Count(c => c.Status == ChargerStatus.AVAILABLE),
            x.CreatedAt,
            x.UpdatedAt
        );

    private static StationDetailResponse MapDetail(Station x) =>
        new(
            x.Id,
            x.Name,
            x.Address,
            x.Lat,
            x.Lng,
            x.Status,
            x.Chargers.Count,
            x.Chargers.Count(c => c.Status == ChargerStatus.AVAILABLE),
            x.CreatedAt,
            x.UpdatedAt
        );

    private static void ValidateCreate(CreateStationRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            throw new InvalidOperationException("Name khong duoc rong.");
        if (string.IsNullOrWhiteSpace(req.Address))
            throw new InvalidOperationException("Address khong duoc rong.");
    }

    private static StationStatus? ParseNullableStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return null;
        if (!Enum.TryParse<StationStatus>(status.Trim(), true, out var parsed))
            throw new InvalidOperationException("Status khong hop le.");
        return parsed;
    }

    /// <summary>
    /// Lấy danh sách trạm sạc gần một tọa độ cho trước, sắp xếp tăng dần theo khoảng cách.
    /// Khoảng cách tính bằng công thức Haversine (đường chim bay).
    /// </summary>
    /// <param name="lat">Vĩ độ điểm tham chiếu (-90 đến 90)</param>
    /// <param name="lng">Kinh độ điểm tham chiếu (-180 đến 180)</param>
    /// <param name="radiusKm">Bán kính tìm kiếm tính bằng km (1–200, mặc định 10)</param>
    /// <param name="limit">Số lượng kết quả tối đa (1–50, mặc định 20)</param>
    public async Task<PagedResult<NearbyStationItem>> GetNearbyAsync(
        double lat,
        double lng,
        double radiusKm = 10,
        int page = 1,
        int pageSize = 20,
        bool onlyAvailable = false,
        CancellationToken ct = default)
    {
        // --- Validation ---
        if (lat < -90 || lat > 90)
            throw new InvalidOperationException("lat phải nằm trong khoảng [-90, 90].");
        if (lng < -180 || lng > 180)
            throw new InvalidOperationException("lng phải nằm trong khoảng [-180, 180].");
        if (radiusKm <= 0 || radiusKm > 200)
            throw new InvalidOperationException("radiusKm phải nằm trong khoảng (0, 200].");
        
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        if (pageSize > 100) pageSize = 100;

        // --- Query + Haversine phía application ---
        var stations = await _stations.FindAllWithCoordinatesAsync(ct);

        var query = stations
            .Select(s =>
            {
                var dist = HaversineKm(lat, lng, (double)s.Lat!, (double)s.Lng!);
                return (station: s, distKm: dist);
            })
            .Where(x => x.distKm <= radiusKm);

        if (onlyAvailable)
        {
            query = query.Where(x => x.station.Chargers.Any(c => c.Status == ChargerStatus.AVAILABLE));
        }

        var total = query.Count();

        var result = query
            .OrderBy(x => x.distKm)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new NearbyStationItem(
                Id: x.station.Id,
                Name: x.station.Name,
                Address: x.station.Address,
                Lat: x.station.Lat!.Value,
                Lng: x.station.Lng!.Value,
                Status: x.station.Status,
                TotalChargers: x.station.Chargers.Count,
                AvailableChargers: x.station.Chargers.Count(c => c.Status == ChargerStatus.AVAILABLE),
                DistanceKm: Math.Round(x.distKm, 3),
                CreatedAt: x.station.CreatedAt,
                UpdatedAt: x.station.UpdatedAt
            ))
            .ToList();

        return new PagedResult<NearbyStationItem>(page, pageSize, total, result);
    }

    /// <summary>
    /// Công thức Haversine: tính khoảng cách (km) giữa hai điểm trên mặt cầu Trái Đất.
    /// </summary>
    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0; // Bán kính Trái Đất (km)
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2))
              * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRad(double deg) => deg * Math.PI / 180.0;
}


