using Backend.Application.DTOs.Stations;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class StationService
{
    private readonly IStationRepository _stations;

    public StationService(IStationRepository stations) => _stations = stations;

    public async Task<PagedStationResult<StationListItem>> ListAsync(
        string? search,
        string? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var parsedStatus = ParseNullableStatus(status);
        var (stations, total) = await _stations.SearchAsync(search, parsedStatus, page, pageSize, ct);

        var items = stations.Select(MapList).ToList();

        var finalPage = page <= 0 ? 1 : page;
        var finalPageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 100);
        return new PagedStationResult<StationListItem>(finalPage, finalPageSize, total, items);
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

        station.Status = ParseRequiredStatus(req.Status);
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
            x.Status.ToString(),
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
            x.Status.ToString(),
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

    private static StationStatus ParseRequiredStatus(string status)
    {
        if (!Enum.TryParse<StationStatus>(status?.Trim(), true, out var parsed))
            throw new InvalidOperationException("Status khong hop le.");
        return parsed;
    }

    private static StationStatus? ParseNullableStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status)) return null;
        if (!Enum.TryParse<StationStatus>(status.Trim(), true, out var parsed))
            throw new InvalidOperationException("Status khong hop le.");
        return parsed;
    }
}

