using Backend.Application.DTOs.Users;

namespace Backend.Application.Interfaces;

public interface IStationSuggestionService
{
    Task<UpdateUserLocationResponse> TrySuggestNearbyAvailableStationAsync(Guid userId, decimal latitude, decimal longitude, CancellationToken ct, bool isManual = false);
    Task<bool> TrackNotificationOpenedAsync(Guid logId, Guid userId, CancellationToken ct);
}
