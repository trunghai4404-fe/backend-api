using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IStationSuggestionLogRepository
{
    Task<StationSuggestionLog?> FindByIdAsync(Guid id, CancellationToken ct);
    Task<List<StationSuggestionLog>> GetLogsForUserAsync(Guid userId, DateTimeOffset since, CancellationToken ct);
    Task<int> GetCountForUserTodayAsync(Guid userId, DateTimeOffset startOfToday, CancellationToken ct);
    Task<bool> HasRecentSuggestionForStationAsync(Guid userId, Guid stationId, DateTimeOffset since, CancellationToken ct);
    Task AddAsync(StationSuggestionLog log, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
