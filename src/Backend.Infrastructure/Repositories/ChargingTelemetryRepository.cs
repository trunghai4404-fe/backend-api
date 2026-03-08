using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class ChargingTelemetryRepository : IChargingTelemetryRepository
{
    private readonly AppDbContext _db;
    public ChargingTelemetryRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(ChargingTelemetry t, CancellationToken ct)
        => await _db.ChargingTelemetry.AddAsync(t, ct);
    public async Task<List<ChargingTelemetry>> GetBySessionIdAsync(Guid sessionId, int limit, CancellationToken ct)
    {
        return await _db.ChargingTelemetry
            .Where(x => x.SessionId == sessionId)
            .OrderByDescending(x => x.Ts)
            .Take(limit)
            .ToListAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}