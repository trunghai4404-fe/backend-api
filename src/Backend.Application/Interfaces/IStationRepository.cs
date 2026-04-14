using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface IStationRepository
{
    Task<(IReadOnlyList<Station> stations, long total)> SearchAsync(
        string? search,
        StationStatus? status,
        bool onlyAvailable,
        int page,
        int pageSize,
        CancellationToken ct
    );

    Task<Station?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(Station station, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>
    /// Lấy tất cả station ACTIVE có lat/lng để tính khoảng cách phía application.
    /// </summary>
    Task<IReadOnlyList<Station>> FindAllWithCoordinatesAsync(CancellationToken ct);
}

