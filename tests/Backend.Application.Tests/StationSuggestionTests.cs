using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Xunit;
using Backend.Application.DTOs.Users;
using Backend.Application.Interfaces;
using Backend.Application.Services;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Tests;

public class StationSuggestionTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _stationId = Guid.NewGuid();
    private readonly Guid _chargerId = Guid.NewGuid();

    [Fact]
    public async Task FeatureDisabled_ReturnsSuggestionDisabled()
    {
        var options = new StationSuggestionOptions { Enabled = false };
        var service = CreateSuggestionService(options, out _, out _, out _, out _, out _, out _, out _, out _, out _);

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.SuggestionSent);
        Assert.Equal("SUGGESTION_DISABLED", result.Reason);
    }

    [Fact]
    public async Task UserInactive_ReturnsUserNotActive()
    {
        var options = new StationSuggestionOptions { Enabled = true };
        var service = CreateSuggestionService(options, out var userRepo, out _, out _, out _, out _, out _, out _, out _, out _);
        userRepo.CurrentUser = new User { Id = _userId, IsActive = false };

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.SuggestionSent);
        Assert.Equal("USER_NOT_ACTIVE", result.Reason);
    }

    [Fact]
    public async Task UserPreferenceDisabled_ReturnsNotificationDisabled()
    {
        var options = new StationSuggestionOptions { Enabled = true };
        var service = CreateSuggestionService(options, out _, out var prefRepo, out _, out _, out _, out _, out _, out _, out _);
        prefRepo.Preference = new UserNotificationPreference { UserId = _userId, NearbyStationSuggestionEnabled = false };

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.SuggestionSent);
        Assert.Equal("NOTIFICATION_DISABLED", result.Reason);
    }

    [Fact]
    public async Task NoFcmTokens_ReturnsNoFcmToken()
    {
        var options = new StationSuggestionOptions { Enabled = true };
        var service = CreateSuggestionService(options, out _, out _, out var deviceRepo, out _, out _, out _, out _, out _, out _);
        deviceRepo.Devices.Clear();

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.SuggestionSent);
        Assert.Equal("NO_FCM_TOKEN", result.Reason);
    }

    [Fact]
    public async Task ActiveSession_ReturnsHasActiveSession()
    {
        var options = new StationSuggestionOptions { Enabled = true };
        var service = CreateSuggestionService(options, out _, out _, out _, out var sessionRepo, out _, out _, out _, out _, out _);
        sessionRepo.HasActiveSession = true;

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.SuggestionSent);
        Assert.Equal("HAS_ACTIVE_SESSION", result.Reason);
    }

    [Fact]
    public async Task ActiveBooking_ReturnsHasActiveBooking()
    {
        var options = new StationSuggestionOptions { Enabled = true };
        var service = CreateSuggestionService(options, out _, out _, out _, out _, out var bookingRepo, out _, out _, out _, out _);
        bookingRepo.ActiveBooking = new Booking { UserId = _userId, Status = BookingStatus.Pending };

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.SuggestionSent);
        Assert.Equal("HAS_ACTIVE_BOOKING", result.Reason);
    }

    [Fact]
    public async Task NoActiveStations_ReturnsNoAvailableStation()
    {
        var options = new StationSuggestionOptions { Enabled = true };
        var service = CreateSuggestionService(options, out _, out _, out _, out _, out _, out var stationRepo, out _, out _, out _);
        stationRepo.Stations.Clear();

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.SuggestionSent);
        Assert.Equal("NO_AVAILABLE_STATION", result.Reason);
    }

    [Fact]
    public async Task SuggestionFailsOnFcmError_ReturnsFcmSendFailed()
    {
        var options = new StationSuggestionOptions { Enabled = true };
        var service = CreateSuggestionService(options, out _, out _, out _, out _, out _, out _, out _, out _, out var pushService);
        pushService.ThrowError = true;

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.False(result.SuggestionSent);
        Assert.Equal("FCM_SEND_FAILED", result.Reason);
    }

    [Fact]
    public async Task SuggestionSucceeds_CreatesNotificationAndLog()
    {
        var options = new StationSuggestionOptions { Enabled = true };
        var service = CreateSuggestionService(options, out _, out _, out _, out _, out _, out _, out var notifRepo, out var logRepo, out _);

        var result = await service.TrySuggestNearbyAvailableStationAsync(_userId, 10.762622m, 106.660172m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.True(result.SuggestionSent);
        Assert.Null(result.Reason);

        var log = Assert.Single(logRepo.Logs);
        Assert.Equal(_stationId, log.StationId);
        Assert.Equal("SENT", log.Status);
        Assert.NotNull(log.SentAt);

        var notification = Assert.Single(notifRepo.Notifications);
        Assert.Equal(_userId, notification.UserId);
        Assert.True(notification.IsSent);
        Assert.NotNull(notification.SentAt);
    }

    private StationSuggestionService CreateSuggestionService(
        StationSuggestionOptions options,
        out FakeUserRepository userRepo,
        out FakeUserNotificationPreferenceRepository prefRepo,
        out FakeUserDeviceRepository deviceRepo,
        out FakeChargingSessionRepository sessionRepo,
        out FakeBookingRepository bookingRepo,
        out FakeStationRepository stationRepo,
        out FakeNotificationRepository notifRepo,
        out FakeStationSuggestionLogRepository logRepo,
        out FakePushNotificationService pushService)
    {
        userRepo = new FakeUserRepository { CurrentUser = new User { Id = _userId, IsActive = true } };
        prefRepo = new FakeUserNotificationPreferenceRepository();
        deviceRepo = new FakeUserDeviceRepository();
        deviceRepo.Devices.Add(new UserDevice { UserId = _userId, FcmToken = "valid-token" });
        sessionRepo = new FakeChargingSessionRepository();
        bookingRepo = new FakeBookingRepository();
        
        var charger = new Charger
        {
            Id = _chargerId,
            StationId = _stationId,
            Status = ChargerStatus.AVAILABLE
        };
        var station = new Station
        {
            Id = _stationId,
            Name = "Trạm sạc test",
            Lat = 10.762000m,
            Lng = 106.660000m,
            Status = StationStatus.ACTIVE,
            Chargers = new List<Charger> { charger }
        };
        stationRepo = new FakeStationRepository();
        stationRepo.Stations.Add(station);

        notifRepo = new FakeNotificationRepository();
        logRepo = new FakeStationSuggestionLogRepository();
        pushService = new FakePushNotificationService();

        var opt = Microsoft.Extensions.Options.Options.Create(options);

        return new StationSuggestionService(
            userRepo,
            prefRepo,
            deviceRepo,
            sessionRepo,
            bookingRepo,
            stationRepo,
            notifRepo,
            logRepo,
            pushService,
            opt);
    }

    // Fakes
    private sealed class FakeUserRepository : IUserRepository
    {
        public User? CurrentUser { get; set; }
        public Task<User?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(CurrentUser);
        public Task<User?> FindByPhoneOrEmailAsync(string phoneOrEmail, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> PhoneExistsAsync(string phone, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> EmailExistsAsync(string email, CancellationToken ct) => throw new NotImplementedException();
        public Task AddUserAsync(User user, CancellationToken ct) => throw new NotImplementedException();
        public Task AddUserRoleAsync(UserRoleMap role, CancellationToken ct) => throw new NotImplementedException();
        public Task<string[]> GetUserRolesAsync(Guid userId, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> EmailExistsForOtherAsync(string email, Guid currentUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> PhoneExistsForOtherAsync(string phone, Guid currentUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<User?> FindByExternalLoginAsync(string provider, string providerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task AddExternalLoginAsync(UserExternalLogin externalLogin, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> HasExternalLoginAsync(Guid userId, string provider, CancellationToken ct) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<(IReadOnlyList<User> users, long total)> SearchUsersAsync(string? search, bool? isActive, bool? isVerified, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task SetUserActiveAsync(Guid userId, bool isActive, CancellationToken ct) => throw new NotImplementedException();
        public Task ReplaceUserRolesAsync(Guid userId, string[] roles, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FakeUserNotificationPreferenceRepository : IUserNotificationPreferenceRepository
    {
        public UserNotificationPreference? Preference { get; set; }
        public Task<UserNotificationPreference?> FindByUserIdAsync(Guid userId, CancellationToken ct) => Task.FromResult(Preference);
        public Task AddAsync(UserNotificationPreference preference, CancellationToken ct) { Preference = preference; return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeUserDeviceRepository : IUserDeviceRepository
    {
        public List<UserDevice> Devices { get; } = new();
        public Task<UserDevice?> FindByTokenAsync(string fcmToken, CancellationToken ct) => Task.FromResult(Devices.FirstOrDefault(x => x.FcmToken == fcmToken));
        public Task<List<UserDevice>> GetByUserIdAsync(Guid userId, CancellationToken ct) => Task.FromResult(Devices.Where(x => x.UserId == userId).ToList());
        public Task AddAsync(UserDevice userDevice, CancellationToken ct) { Devices.Add(userDevice); return Task.CompletedTask; }
        public Task DeleteAsync(UserDevice userDevice, CancellationToken ct) { Devices.Remove(userDevice); return Task.CompletedTask; }
        public Task<List<string>> GetAllTokensAsync(CancellationToken ct) => Task.FromResult(Devices.Select(x => x.FcmToken).ToList());
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeChargingSessionRepository : IChargingSessionRepository
    {
        public bool HasActiveSession { get; set; }
        public Task<bool> HasOpenSessionByUserAsync(Guid userId, Guid? excludedSessionId, CancellationToken ct) => Task.FromResult(HasActiveSession);
        public Task<ChargingSession?> FindByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task<(IReadOnlyList<ChargingSession> sessions, long total)> SearchAsync(Guid? userId, Guid? chargerId, SessionState? state, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task<(decimal totalEnergyKwh, decimal totalPaidAmount)> GetTotalsAsync(Guid? userId, Guid? chargerId, SessionState? state, DateTime? from, DateTime? to, CancellationToken ct) => throw new NotImplementedException();
        public Task<Dictionary<SessionState, int>> GetStateSummaryAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task AddAsync(ChargingSession session, CancellationToken ct) => throw new NotImplementedException();
        public Task DeleteAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeBookingRepository : IBookingRepository
    {
        public Booking? ActiveBooking { get; set; }
        public Task<Booking?> GetActiveBookingForUserAsync(Guid userId, CancellationToken ct) => Task.FromResult(ActiveBooking);
        public Task<Booking?> FindByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task<Booking?> GetActiveBookingForChargerAsync(Guid chargerId, CancellationToken ct) => throw new NotImplementedException();
        public Task<Booking?> GetActiveBookingForUserAndChargerAsync(Guid userId, Guid chargerId, CancellationToken ct) => throw new NotImplementedException();
        public Task<Booking?> FindRelevantForSessionAsync(Guid userId, Guid chargerId, DateTime? sessionStartAt, DateTime? sessionEndAt, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Booking>> GetExpiredPendingBookingsAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<Booking?> GetRefundableBookingForChargerAsync(Guid chargerId, CancellationToken ct) => throw new NotImplementedException();
        public Task AddAsync(Booking booking, CancellationToken ct) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeStationRepository : IStationRepository
    {
        public List<Station> Stations { get; } = new();
        public Task<IReadOnlyList<Station>> FindAllWithCoordinatesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Station>>(Stations);
        public Task<Station?> FindByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task AddAsync(Station station, CancellationToken ct) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<(IReadOnlyList<Station> stations, long total)> SearchAsync(string? search, StationStatus? status, bool onlyAvailable, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FakeNotificationRepository : INotificationRepository
    {
        public List<Notification> Notifications { get; } = new();
        public Task AddAsync(Notification notification, CancellationToken ct) { Notifications.Add(notification); return Task.CompletedTask; }
        public Task<Notification?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Notifications.FirstOrDefault(x => x.Id == id));
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
        public Task AddRangeAsync(IEnumerable<Notification> notifications, CancellationToken ct) => throw new NotImplementedException();
        public Task AddBroadcastAsync(string title, string body, NotificationType type, string? data, DateTimeOffset? scheduledAt, bool isSent, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> IsBroadcastReadAsync(Guid notificationId, Guid userId, CancellationToken ct) => throw new NotImplementedException();
        public Task MarkBroadcastAsReadAsync(Guid notificationId, Guid userId, CancellationToken ct) => throw new NotImplementedException();
        public Task<int> GetTotalUsersCountAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<int> GetReadCountAsync(Guid notificationId, CancellationToken ct) => throw new NotImplementedException();
        public Task AddGroupNotificationAsync(IEnumerable<Guid> userIds, string title, string body, NotificationType type, string? data, DateTimeOffset? scheduledAt, bool isSent, CancellationToken ct) => throw new NotImplementedException();
        public Task<(IReadOnlyList<Notification> items, long total)> SearchAsync(Guid? userId, bool? isSent, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Notification>> GetPendingNotificationsAsync(DateTimeOffset dueAt, int limit, CancellationToken ct) => throw new NotImplementedException();
        public Task DeleteAsync(Notification notification, CancellationToken ct) => throw new NotImplementedException();
        public Task<int> GetUnreadCountAsync(Guid userId, CancellationToken ct) => throw new NotImplementedException();
        public Task<(IReadOnlyList<Notification> items, long total)> GetByUserIdAsync(Guid userId, bool? isRead, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FakeStationSuggestionLogRepository : IStationSuggestionLogRepository
    {
        public List<StationSuggestionLog> Logs { get; } = new();
        public Task AddAsync(StationSuggestionLog log, CancellationToken ct) { Logs.Add(log); return Task.CompletedTask; }
        public Task<StationSuggestionLog?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Logs.FirstOrDefault(x => x.Id == id));
        public Task<List<StationSuggestionLog>> GetLogsForUserAsync(Guid userId, DateTimeOffset since, CancellationToken ct)
            => Task.FromResult(Logs.Where(x => x.UserId == userId && (x.Status == "SENT" || x.Status == "OPENED") && (x.SentAt ?? x.CreatedAt) >= since).ToList());
        public Task<int> GetCountForUserTodayAsync(Guid userId, DateTimeOffset startOfToday, CancellationToken ct)
            => Task.FromResult(Logs.Count(x => x.UserId == userId && (x.Status == "SENT" || x.Status == "OPENED") && x.CreatedAt >= startOfToday));
        public Task<bool> HasRecentSuggestionForStationAsync(Guid userId, Guid stationId, DateTimeOffset since, CancellationToken ct)
            => Task.FromResult(Logs.Any(x => x.UserId == userId && x.StationId == stationId && (x.Status == "SENT" || x.Status == "OPENED") && (x.SentAt ?? x.CreatedAt) >= since));
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakePushNotificationService : IPushNotificationService
    {
        public bool ThrowError { get; set; }
        public Task SendPushAsync(IEnumerable<string> tokens, string title, string body, string? type, string? dataPayload)
        {
            if (ThrowError) throw new Exception("FCM Service unreachable");
            return Task.CompletedTask;
        }
    }
}
