using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Backend.Application.DTOs.Users;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;

namespace Backend.Application.Services;

public class UserLocationService : IUserLocationService
{
    private readonly IUserLocationRepository _userLocationRepo;
    private readonly IStationSuggestionService _suggestionService;
    private readonly StationSuggestionOptions _options;

    public UserLocationService(
        IUserLocationRepository userLocationRepo,
        IStationSuggestionService suggestionService,
        IOptions<StationSuggestionOptions> options)
    {
        _userLocationRepo = userLocationRepo;
        _suggestionService = suggestionService;
        _options = options.Value;
    }

    public async Task<UpdateUserLocationResponse> UpdateLocationAsync(Guid userId, UpdateUserLocationRequest request, CancellationToken ct)
    {
        if (request.Latitude < -90 || request.Latitude > 90 || request.Longitude < -180 || request.Longitude > 180)
        {
            return new UpdateUserLocationResponse
            {
                Success = false,
                SuggestionSent = false,
                Reason = "LOCATION_INVALID"
            };
        }

        var now = DateTimeOffset.UtcNow;
        var location = await _userLocationRepo.FindByUserIdAsync(userId, ct);
        
        var isManual = request.Source == "MANUAL_REFRESH";
        bool shouldTriggerSuggestion = true;

        if (location != null)
        {
            double distanceM = CalculateDistanceMeters(
                (double)location.Latitude, (double)location.Longitude,
                (double)request.Latitude, (double)request.Longitude);

            var timeDiff = now - (location.UpdatedAt ?? location.CreatedAt);

            if (!isManual && distanceM < _options.MinMoveDistanceMeters && timeDiff.TotalMinutes < 5)
            {
                shouldTriggerSuggestion = false;
            }

            location.Latitude = request.Latitude;
            location.Longitude = request.Longitude;
            location.Accuracy = request.Accuracy;
            location.Source = request.Source;
            location.UpdatedAt = now;
        }
        else
        {
            location = new UserLocation
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Latitude = request.Latitude,
                Longitude = request.Longitude,
                Accuracy = request.Accuracy,
                Source = request.Source,
                CreatedAt = now,
                UpdatedAt = now
            };
            await _userLocationRepo.AddAsync(location, ct);
        }

        await _userLocationRepo.SaveChangesAsync(ct);

        if (!shouldTriggerSuggestion && !isManual)
        {
            return new UpdateUserLocationResponse
            {
                Success = true,
                SuggestionSent = false,
                Reason = "LOCATION_NOT_MOVED_SIGNIFICANTLY"
            };
        }

        return await _suggestionService.TrySuggestNearbyAvailableStationAsync(userId, request.Latitude, request.Longitude, ct, isManual);
    }

    private double CalculateDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000.0; // Earth radius in meters
        double dLat = ToRad(lat2 - lat1);
        double dLon = ToRad(lon2 - lon1);
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private double ToRad(double deg) => deg * Math.PI / 180.0;
}
