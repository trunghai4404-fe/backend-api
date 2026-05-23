using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using MimeKit.Cryptography;

namespace Backend.Infrastructure.Repositories;

public class ChargingSessionRepository : IChargingSessionRepository
{
    private readonly AppDbContext _db;
    private static readonly SessionState[] OpenSessionStates =
    [
        SessionState.CREATED,
        SessionState.RUNNING,
        SessionState.PAUSED,
        SessionState.STOPPED
    ];

    public ChargingSessionRepository(AppDbContext db)
    {
        _db = db;
    }
    public async Task<(IReadOnlyList<ChargingSession> sessions, long total)> SearchAsync(
        Guid? userId,
        Guid? chargerId,
        SessionState? state,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        if (pageSize > 100) pageSize = 100;

        var q = _db.ChargingSessions
            .Include(x => x.Charger)
            .AsNoTracking()
            .AsQueryable();

        if (userId.HasValue)
        {
            q = q.Where(x => x.UserId == userId.Value);
        }
        if (chargerId.HasValue)
            q = q.Where(x => x.ChargerId == chargerId.Value);

        if (state.HasValue)
            q = q.Where(x => x.State == state.Value);

        if (from.HasValue)
            q = q.Where(x => x.CreatedAt >= from.Value);

        if (to.HasValue)
            q = q.Where(x => x.CreatedAt <= to.Value);

        var total = await q.LongCountAsync(ct);

        var sessions = await q
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();


        return (sessions, total);
    }

    public async Task<(decimal totalEnergyKwh, decimal totalPaidAmount)> GetTotalsAsync(
        Guid? userId,
        Guid? chargerId,
        SessionState? state,
        DateTime? from,
        DateTime? to,
        CancellationToken ct
    )
    {
        var q = _db.ChargingSessions.AsNoTracking().AsQueryable();

        if (userId.HasValue)
            q = q.Where(x => x.UserId == userId.Value);

        if (chargerId.HasValue)
            q = q.Where(x => x.ChargerId == chargerId.Value);

        if (state.HasValue)
            q = q.Where(x => x.State == state.Value);

        if (from.HasValue)
            q = q.Where(x => x.CreatedAt >= from.Value);

        if (to.HasValue)
            q = q.Where(x => x.CreatedAt <= to.Value);

        var totals = await q.GroupBy(x => 1)
            .Select(g => new
            {
                TotalEnergy = g.Sum(x => x.EnergyKwh),
                TotalPaid = g.Sum(x => x.Cost)
            })
            .FirstOrDefaultAsync(ct);

        return (
            totalEnergyKwh: totals?.TotalEnergy ?? 0m,
            totalPaidAmount: totals?.TotalPaid ?? 0m
        );
    }

    public async Task<ChargingSession?> FindByIdAsync(Guid id, CancellationToken ct)
        => await _db.ChargingSessions
            .Include(x => x.Charger)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<Dictionary<SessionState, int>> GetStateSummaryAsync(CancellationToken ct)
    {
        var summary = await _db.ChargingSessions
            .GroupBy(x => x.State)
            .Select(g => new { State = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.State, x => x.Count, ct);

        // Đảm bảo tất cả states đều có trong dictionary, kể cả count = 0
        var allStates = Enum.GetValues<SessionState>();
        foreach (var state in allStates)
        {
            if (!summary.ContainsKey(state))
                summary[state] = 0;
        }

        return summary;
    }

    public Task<bool> HasOpenSessionByUserAsync(Guid userId, Guid? excludedSessionId, CancellationToken ct)
    {
        var query = _db.ChargingSessions
            .AsNoTracking()
            .Where(x => x.UserId == userId && OpenSessionStates.Contains(x.State));

        if (excludedSessionId.HasValue)
        {
            query = query.Where(x => x.Id != excludedSessionId.Value);
        }

        return query.AnyAsync(ct);
    }

    public async Task AddAsync(ChargingSession session, CancellationToken ct)
        => await _db.ChargingSessions.AddAsync(session, ct);

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var session = await _db.ChargingSessions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (session != null)
        {
            _db.ChargingSessions.Remove(session);
            await SaveChangesAsync(ct);
        }
    }

    public Task SaveChangesAsync(CancellationToken ct)
        => _db.SaveChangesAsync(ct);

}
