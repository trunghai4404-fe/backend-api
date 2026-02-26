using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface IChargerRepository
{
    Task<(IReadOnlyList<Charger> chargers, long total)> SearchAsync(
        string? search,
        ChargerStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    );

    Task<(IReadOnlyList<Charger> chargers, long total)> GetByStationAsync(
        Guid stationId,
        ChargerStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    );

    Task<Charger?> FindByIdAsync(Guid id, CancellationToken ct);

    Task<Charger?> FindByCodeAsync(string chargerCode, CancellationToken ct);

    Task<bool> ExistsByCodeAsync(string chargerCode, CancellationToken ct);

    Task AddAsync(Charger charger, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}