using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;

namespace Backend.Infrastructure.Repositories;

public class StationSuggestionLogRepository : IStationSuggestionLogRepository
{
    private readonly AppDbContext _db;

    public StationSuggestionLogRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<StationSuggestionLog?> FindByIdAsync(Guid id, CancellationToken ct)
    {
        return _db.StationSuggestionLogs
            .Include(x => x.Notification)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public Task<List<StationSuggestionLog>> GetLogsForUserAsync(Guid userId, DateTimeOffset since, CancellationToken ct)
    {
        return _db.StationSuggestionLogs
            .Where(x => x.UserId == userId && 
                       (x.Status == "SENT" || x.Status == "OPENED") && 
                       (x.SentAt ?? x.CreatedAt) >= since)
            .ToListAsync(ct);
    }

    public Task<int> GetCountForUserTodayAsync(Guid userId, DateTimeOffset startOfToday, CancellationToken ct)
    {
        return _db.StationSuggestionLogs
            .CountAsync(x => x.UserId == userId && 
                             (x.Status == "SENT" || x.Status == "OPENED") && 
                             x.CreatedAt >= startOfToday, ct);
    }

    public Task<bool> HasRecentSuggestionForStationAsync(Guid userId, Guid stationId, DateTimeOffset since, CancellationToken ct)
    {
        return _db.StationSuggestionLogs
            .AnyAsync(x => x.UserId == userId && 
                           x.StationId == stationId && 
                           (x.Status == "SENT" || x.Status == "OPENED") && 
                           (x.SentAt ?? x.CreatedAt) >= since, ct);
    }

    public async Task AddAsync(StationSuggestionLog log, CancellationToken ct)
    {
        await _db.StationSuggestionLogs.AddAsync(log, ct);
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        return _db.SaveChangesAsync(ct);
    }
}
