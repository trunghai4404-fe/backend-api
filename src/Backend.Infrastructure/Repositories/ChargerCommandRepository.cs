using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MimeKit.Cryptography;

namespace Backend.Infrastructure.Repositories;

public class ChargerCommandRepository : IChargerCommandRepository
{
    private readonly AppDbContext _db;

    public ChargerCommandRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(ChargerCommand cmd, CancellationToken ct)
        => await _db.ChargerCommands.AddAsync(cmd, ct);

    public async Task<ChargerCommand?> FindByIdAsync(Guid id, CancellationToken ct)
        => await _db.ChargerCommands.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<IReadOnlyList<ChargerCommand>> GetPendingByChargerAsync(Guid chargerId, CancellationToken ct)
        => await _db.ChargerCommands
            .AsNoTracking()
            .Where(x => x.ChargerId == chargerId && x.Status == CommandStatus.QUEUED)
            .OrderBy(x => x.RequestedAt)
            .ToListAsync(ct);

    public Task<ChargerCommand?> FindActiveBySessionAndTypeAsync(Guid sessionId, CommandType type, CancellationToken ct)
        => _db.ChargerCommands
            .Where(x =>
                x.SessionId == sessionId &&
                x.Type == type &&
                (x.Status == CommandStatus.QUEUED || x.Status == CommandStatus.SEND))
            .OrderByDescending(x => x.RequestedAt)
            .FirstOrDefaultAsync(ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
