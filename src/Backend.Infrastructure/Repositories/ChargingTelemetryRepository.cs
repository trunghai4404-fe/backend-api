using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;

namespace Backend.Infrastructure.Repositories;

public class ChargingTelemetryRepository : IChargingTelemetryRepository
{
    private readonly AppDbContext _db;
    public ChargingTelemetryRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(ChargingTelemetry t, CancellationToken ct)
        => await _db.ChargingTelemetry.AddAsync(t, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}