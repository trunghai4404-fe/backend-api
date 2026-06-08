using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Backend.Application.DTOs.Users;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class StationSuggestionService : IStationSuggestionService
{
    private readonly IUserRepository _userRepo;
    private readonly IUserNotificationPreferenceRepository _prefRepo;
    private readonly IUserDeviceRepository _deviceRepo;
    private readonly IChargingSessionRepository _sessionRepo;
    private readonly IBookingRepository _bookingRepo;
    private readonly IStationRepository _stationRepo;
    private readonly INotificationRepository _notificationRepo;
    private readonly IStationSuggestionLogRepository _suggestionLogRepo;
    private readonly IPushNotificationService _pushService;
    private readonly StationSuggestionOptions _options;

    public StationSuggestionService(
        IUserRepository userRepo,
        IUserNotificationPreferenceRepository prefRepo,
        IUserDeviceRepository deviceRepo,
        IChargingSessionRepository sessionRepo,
        IBookingRepository bookingRepo,
        IStationRepository stationRepo,
        INotificationRepository notificationRepo,
        IStationSuggestionLogRepository suggestionLogRepo,
        IPushNotificationService pushService,
        IOptions<StationSuggestionOptions> options)
    {
        _userRepo = userRepo;
        _prefRepo = prefRepo;
        _deviceRepo = deviceRepo;
        _sessionRepo = sessionRepo;
        _bookingRepo = bookingRepo;
        _stationRepo = stationRepo;
        _notificationRepo = notificationRepo;
        _suggestionLogRepo = suggestionLogRepo;
        _pushService = pushService;
        _options = options.Value;
    }

    public async Task<UpdateUserLocationResponse> TrySuggestNearbyAvailableStationAsync(Guid userId, decimal latitude, decimal longitude, CancellationToken ct, bool isManual = false)
    {
        // 1. Check if the suggestion feature is globally enabled
        if (!_options.Enabled)
        {
            return NotSent("SUGGESTION_DISABLED");
        }

        // 2. Validate if user is active
        var user = await _userRepo.FindByIdAsync(userId, ct);
        if (user == null || !user.IsActive)
        {
            return NotSent("USER_NOT_ACTIVE");
        }

        // 3. Check user notification preference
        var preference = await _prefRepo.FindByUserIdAsync(userId, ct);
        if (preference != null && !preference.NearbyStationSuggestionEnabled)
        {
            return NotSent("NOTIFICATION_DISABLED");
        }

        // 4. Check if user has active devices (FCM tokens)
        var devices = await _deviceRepo.GetByUserIdAsync(userId, ct);
        var tokens = devices.Select(x => x.FcmToken).Where(t => !string.IsNullOrEmpty(t)).ToList();
        if (!tokens.Any())
        {
            return NotSent("NO_FCM_TOKEN");
        }

        // 5. Check active sessions (RUNNING or PAUSED)
        var hasActiveSession = await _sessionRepo.HasOpenSessionByUserAsync(userId, null, ct);
        if (hasActiveSession)
        {
            return NotSent("HAS_ACTIVE_SESSION");
        }

        // 6. Check active bookings (Pending or Active)
        var activeBooking = await _bookingRepo.GetActiveBookingForUserAsync(userId, ct);
        if (activeBooking != null)
        {
            return NotSent("HAS_ACTIVE_BOOKING");
        }

        // 7. Check cooldown limits (SENT or OPENED)
        if (!isManual)
        {
            var today = DateTimeOffset.UtcNow.Date;
            var startOfToday = new DateTimeOffset(today, TimeSpan.Zero);
            var suggestionsCountToday = await _suggestionLogRepo.GetCountForUserTodayAsync(userId, startOfToday, ct);
            if (suggestionsCountToday >= _options.MaxSuggestionPerDay)
            {
                return NotSent("RATE_LIMITED");
            }

            var globalCooldownLimit = DateTimeOffset.UtcNow.AddMinutes(-_options.GlobalCooldownMinutes);
            var logs = await _suggestionLogRepo.GetLogsForUserAsync(userId, globalCooldownLimit, ct);
            if (logs.Any())
            {
                return NotSent("RATE_LIMITED");
            }
        }

        // 8. Fetch active stations
        var stations = await _stationRepo.FindAllWithCoordinatesAsync(ct);
        var candidateStations = new List<(Station Station, double DistanceKm, int AvailableChargers)>();

        foreach (var station in stations)
        {
            if (!station.Lat.HasValue || !station.Lng.HasValue) continue;

            double dist = CalculateDistanceKm(
                (double)latitude, (double)longitude,
                (double)station.Lat.Value, (double)station.Lng.Value);

            if (dist > _options.RadiusKm) continue;

            int availableCount = station.Chargers.Count(c => c.Status == ChargerStatus.AVAILABLE);
            if (availableCount < 1) continue;

            candidateStations.Add((station, dist, availableCount));
        }

        if (!candidateStations.Any())
        {
            return NotSent("NO_AVAILABLE_STATION");
        }

        // 9. Apply same station cooldown check
        var sameStationCooldownLimit = DateTimeOffset.UtcNow.AddMinutes(-_options.SameStationCooldownMinutes);
        var eligibleCandidates = new List<(Station Station, double DistanceKm, int AvailableChargers)>();

        foreach (var candidate in candidateStations)
        {
            var isStationInCooldown = !isManual && await _suggestionLogRepo.HasRecentSuggestionForStationAsync(
                userId, candidate.Station.Id, sameStationCooldownLimit, ct);

            if (!isStationInCooldown)
            {
                eligibleCandidates.Add(candidate);
            }
        }

        if (!eligibleCandidates.Any())
        {
            return NotSent("SAME_STATION_RECENTLY_SENT");
        }

        // 10. Rank candidates: primary by distance asc, secondary by available chargers desc
        var bestCandidate = eligibleCandidates
            .OrderBy(x => x.DistanceKm)
            .ThenByDescending(x => x.AvailableChargers)
            .First();

        var chosenStation = bestCandidate.Station;
        var distanceKmStr = bestCandidate.DistanceKm.ToString("F1");
        
        // 11. Create records (Establish relationships in pending state)
        var notificationId = Guid.NewGuid();
        var suggestionLogId = Guid.NewGuid();

        var notification = new Notification
        {
            Id = notificationId,
            UserId = userId,
            Title = "Có trạm sạc khả dụng gần bạn",
            Body = $"{chosenStation.Name} còn {bestCandidate.AvailableChargers} trụ sạc trống, cách bạn khoảng {distanceKmStr} km.",
            Type = NotificationType.NEARBY_AVAILABLE_STATION,
            IsSent = false,
            StationId = chosenStation.Id,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        var log = new StationSuggestionLog
        {
            Id = suggestionLogId,
            UserId = userId,
            StationId = chosenStation.Id,
            NotificationId = notificationId,
            UserLatitude = latitude,
            UserLongitude = longitude,
            DistanceKm = (decimal)bestCandidate.DistanceKm,
            AvailableChargers = bestCandidate.AvailableChargers,
            Status = "PENDING",
            SentAt = null,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await _notificationRepo.AddAsync(notification, ct);
        await _suggestionLogRepo.AddAsync(log, ct);
        await _notificationRepo.SaveChangesAsync(ct);
        await _suggestionLogRepo.SaveChangesAsync(ct);

        // 12. Build FCM payload
        var payloadObj = new
        {
            type = "NEARBY_AVAILABLE_STATION",
            stationId = chosenStation.Id.ToString(),
            stationName = chosenStation.Name,
            distanceKm = distanceKmStr,
            availableChargers = bestCandidate.AvailableChargers.ToString(),
            targetScreen = $"station/{chosenStation.Id}",
            suggestionLogId = suggestionLogId.ToString()
        };
        var payloadJson = JsonSerializer.Serialize(payloadObj);

        notification.Data = payloadJson;

        bool fcmSuccess = false;
        try
        {
            await _pushService.SendPushAsync(
                tokens,
                notification.Title,
                notification.Body,
                "NEARBY_AVAILABLE_STATION",
                payloadJson);
            fcmSuccess = true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"FCM Push failed for suggestions: {ex.Message}");
        }

        // 13. Update statuses based on FCM success
        if (fcmSuccess)
        {
            notification.IsSent = true;
            notification.SentAt = DateTimeOffset.UtcNow;
            
            log.Status = "SENT";
            log.SentAt = DateTimeOffset.UtcNow;

            await _notificationRepo.SaveChangesAsync(ct);
            await _suggestionLogRepo.SaveChangesAsync(ct);

            var topCandidates = isManual
                ? eligibleCandidates
                    .OrderBy(x => x.DistanceKm)
                    .ThenByDescending(x => x.AvailableChargers)
                    .Take(3)
                    .Select(x => new StationSuggestionDto
                    {
                        StationId = x.Station.Id,
                        StationName = x.Station.Name,
                        DistanceKm = (decimal)x.DistanceKm,
                        AvailableChargers = x.AvailableChargers
                    })
                    .ToList()
                : null;

            return new UpdateUserLocationResponse
            {
                Success = true,
                SuggestionSent = true,
                Reason = null,
                SuggestedStations = topCandidates
            };
        }
        else
        {
            notification.IsSent = false;
            log.Status = "FAILED";
            
            await _notificationRepo.SaveChangesAsync(ct);
            await _suggestionLogRepo.SaveChangesAsync(ct);

            return new UpdateUserLocationResponse
            {
                Success = true,
                SuggestionSent = false,
                Reason = "FCM_SEND_FAILED"
            };
        }
    }

    public async Task<bool> TrackNotificationOpenedAsync(Guid logId, Guid userId, CancellationToken ct)
    {
        var log = await _suggestionLogRepo.FindByIdAsync(logId, ct);
        if (log == null || log.UserId != userId) return false;

        log.Status = "OPENED";
        log.OpenedAt = DateTimeOffset.UtcNow;

        if (log.NotificationId.HasValue)
        {
            var notif = await _notificationRepo.FindByIdAsync(log.NotificationId.Value, ct);
            if (notif != null)
            {
                notif.IsRead = true;
                notif.ReadAt = DateTimeOffset.UtcNow;
            }
        }

        await _suggestionLogRepo.SaveChangesAsync(ct);
        await _notificationRepo.SaveChangesAsync(ct);
        return true;
    }

    private double CalculateDistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371.0;
        double dLat = ToRad(lat2 - lat1);
        double dLon = ToRad(lon2 - lon1);
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private double ToRad(double deg) => deg * Math.PI / 180.0;

    private UpdateUserLocationResponse NotSent(string reason)
    {
        return new UpdateUserLocationResponse
        {
            Success = true,
            SuggestionSent = false,
            Reason = reason
        };
    }
}
