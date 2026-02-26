using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface IStationRepository
{
    Task<(IReadOnlyList<Station> stations, long total)> SearchAsync(
        string? search,
        StationStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    );

    Task<Station?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(Station station, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

