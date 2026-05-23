using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface IChargingSessionRepository
{
    Task<ChargingSession?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<ChargingSession> sessions, long total)> SearchAsync(
        Guid? userId,
        Guid? chargerId,
        SessionState? state,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task<(decimal totalEnergyKwh, decimal totalPaidAmount)> GetTotalsAsync(
        Guid? userId,
        Guid? chargerId,
        SessionState? state,
        DateTime? from,
        DateTime? to,
        CancellationToken ct
    );
    Task<Dictionary<SessionState, int>> GetStateSummaryAsync(CancellationToken ct);
    Task<bool> HasOpenSessionByUserAsync(Guid userId, Guid? excludedSessionId, CancellationToken ct);
    Task AddAsync(ChargingSession session, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
