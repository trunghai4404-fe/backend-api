using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface IChargerCommandRepository
{
    Task AddAsync(ChargerCommand cmd, CancellationToken ct);
    Task<ChargerCommand?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ChargerCommand>> GetPendingByChargerAsync(Guid chargerId, CancellationToken ct);
    Task<ChargerCommand?> FindActiveBySessionAndTypeAsync(Guid sessionId, CommandType type, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
