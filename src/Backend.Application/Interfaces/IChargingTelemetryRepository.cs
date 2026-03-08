using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IChargingTelemetryRepository
{
    Task AddAsync(ChargingTelemetry t, CancellationToken ct);
    Task<List<ChargingTelemetry>> GetBySessionIdAsync(Guid sessionId, int limit, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}