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

        var q = _db.ChargingSessions.AsNoTracking().AsQueryable();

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
    public async Task<ChargingSession?> FindByIdAsync(Guid id, CancellationToken ct)
        => await _db.ChargingSessions.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(ChargingSession session, CancellationToken ct)
        => await _db.ChargingSessions.AddAsync(session, ct);

    public Task SaveChangesAsync(CancellationToken ct)
        => _db.SaveChangesAsync(ct);

}