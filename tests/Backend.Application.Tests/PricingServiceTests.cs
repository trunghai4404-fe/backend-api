using Backend.Application.DTOs.Chargers;
using Backend.Application.DTOs.Wallets;
using Backend.Application.Interfaces;
using Backend.Application.Services;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Xunit;

public class PricingServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _stationId = Guid.NewGuid();
    private readonly Guid _chargerId = Guid.NewGuid();

    [Fact]
    public async Task NoRule_UsesBasePrice()
    {
        var service = CreatePricingService(out _, out _);

        var result = await service.CalculatePriceAsync(_chargerId, _userId, DateTimeOffset.Parse("2026-05-22T10:00:00Z"));

        Assert.Equal(3500m, result.FinalPricePerKwh);
        Assert.Empty(result.AppliedRules);
    }

    [Fact]
    public async Task PeakHour_AppliesTimeMultiplier()
    {
        var service = CreatePricingService(out var pricingRepo, out _);
        pricingRepo.Rules.Add(TimeRule(1.3m, "PEAK"));

        var result = await service.CalculatePriceAsync(_chargerId, _userId, DateTimeOffset.Parse("2026-05-22T18:30:00+07:00"));

        Assert.Equal(4600m, result.FinalPricePerKwh);
        Assert.Equal(1.3m, result.TimeMultiplier);
    }

    [Fact]
    public async Task BusyStation_AppliesOccupancyMultiplier()
    {
        var service = CreatePricingService(out var pricingRepo, out _);
        pricingRepo.OccupancyRate = 75m;
        pricingRepo.Rules.Add(OccupancyRule(70m, 90m, 1.2m));

        var result = await service.CalculatePriceAsync(_chargerId, _userId, DateTimeOffset.Parse("2026-05-22T10:00:00Z"));

        Assert.Equal(4200m, result.FinalPricePerKwh);
        Assert.Equal(1.2m, result.OccupancyMultiplier);
    }

    [Fact]
    public async Task Holiday_AppliesHolidayMultiplier()
    {
        var service = CreatePricingService(out var pricingRepo, out _);
        pricingRepo.Rules.Add(HolidayRule(new DateOnly(2026, 4, 30), 1.2m));

        var result = await service.CalculatePriceAsync(_chargerId, _userId, DateTimeOffset.Parse("2026-04-30T09:00:00Z"));

        Assert.Equal(4200m, result.FinalPricePerKwh);
        Assert.Equal(1.2m, result.HolidayMultiplier);
    }

    [Fact]
    public async Task FixedPriceOverride_UsesFixedPrice()
    {
        var service = CreatePricingService(out var pricingRepo, out _);
        pricingRepo.Rules.Add(ManualOverrideRule(4500m));

        var result = await service.CalculatePriceAsync(_chargerId, _userId, DateTimeOffset.Parse("2026-05-22T10:00:00Z"));

        Assert.Equal(4500m, result.FinalPricePerKwh);
    }

    [Fact]
    public async Task MinMaxPrice_ClampsFinalPrice()
    {
        var service = CreatePricingService(out var pricingRepo, out _);
        var rule = TimeRule(3m, "PEAK");
        rule.MaxPricePerKwh = 7000m;
        pricingRepo.Rules.Add(rule);

        var result = await service.CalculatePriceAsync(_chargerId, _userId, DateTimeOffset.Parse("2026-05-22T18:30:00+07:00"));

        Assert.Equal(7000m, result.FinalPricePerKwh);
    }

    [Fact]
    public async Task SessionStart_SavesAppliedPriceAndSnapshot()
    {
        var pricingService = CreatePricingService(out var pricingRepo, out var chargerRepo);
        pricingRepo.Rules.Add(ManualOverrideRule(4500m));

        var sessionRepo = new FakeChargingSessionRepository();
        var invoiceRepo = new FakeInvoiceRepository();
        var walletRepo = new FakeWalletRepository(_userId, 200000m);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Booking:QrSecretKey"] = "test-secret-key"
            })
            .Build();
        var service = new ChargingSessionService(
            sessionRepo,
            chargerRepo,
            invoiceRepo,
            new FakeCurrentUserService(_userId),
            walletRepo,
            new FakeBookingRepository(),
            new FakeUserRepository(),
            new FakePaymentTransactionRepository(),
            new ChargerQrTokenService(config),
            new ChargingStartGuardService(invoiceRepo, sessionRepo, new FakeRealtimeNotifier()),
            pricingService);

        await service.CreateAsync(new(Guid.NewGuid(), 100000m), CancellationToken.None);

        var session = Assert.Single(sessionRepo.Items);
        Assert.Equal(4500m, session.AppliedPricePerKwh);
        Assert.Contains("finalPricePerKwh", session.PricingSnapshotJson);
        Assert.Equal(session.Id, Assert.Single(pricingRepo.Logs).SessionId);
    }

    private PricingService CreatePricingService(out FakePricingRepository pricingRepo, out FakeChargerRepository chargerRepo)
    {
        pricingRepo = new FakePricingRepository();
        chargerRepo = new FakeChargerRepository(new Charger
        {
            Id = _chargerId,
            StationId = _stationId,
            ChargerCode = "CHG-001",
            Status = ChargerStatus.AVAILABLE,
            PricePerKwh = 3500m,
            DynamicPricingEnabled = true,
            Station = new Station
            {
                Id = _stationId,
                Name = "Station",
                Address = "Address",
                DynamicPricingEnabled = true
            }
        });
        return new PricingService(pricingRepo, chargerRepo, new FakeStationRepository(), new FakeCurrentUserService(_userId));
    }

    private PricingRule TimeRule(decimal multiplier, string label) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Peak",
        RuleType = PricingRuleType.TIME_BASED,
        ScopeType = PricingScopeType.GLOBAL,
        Priority = 10,
        IsActive = true,
        TimeWindows =
        {
            new PricingTimeWindow
            {
                Id = Guid.NewGuid(),
                StartTime = new TimeOnly(17, 0),
                EndTime = new TimeOnly(22, 0),
                Multiplier = multiplier,
                Label = label
            }
        }
    };

    private PricingRule OccupancyRule(decimal min, decimal max, decimal multiplier) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Busy",
        RuleType = PricingRuleType.OCCUPANCY_BASED,
        ScopeType = PricingScopeType.GLOBAL,
        Priority = 10,
        IsActive = true,
        OccupancyRules =
        {
            new PricingOccupancyRule
            {
                Id = Guid.NewGuid(),
                MinOccupancyRate = min,
                MaxOccupancyRate = max,
                Multiplier = multiplier,
                Label = "HIGH"
            }
        }
    };

    private PricingRule HolidayRule(DateOnly date, decimal multiplier) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Holiday",
        RuleType = PricingRuleType.HOLIDAY,
        ScopeType = PricingScopeType.GLOBAL,
        Priority = 10,
        IsActive = true,
        Holidays =
        {
            new PricingHoliday
            {
                Id = Guid.NewGuid(),
                Name = "Holiday",
                HolidayDate = date,
                Multiplier = multiplier
            }
        }
    };

    private PricingRule ManualOverrideRule(decimal fixedPrice) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Manual",
        RuleType = PricingRuleType.MANUAL_OVERRIDE,
        ScopeType = PricingScopeType.GLOBAL,
        Priority = 100,
        FixedPricePerKwh = fixedPrice,
        IsActive = true
    };

    private sealed class FakePricingRepository : IPricingRepository
    {
        public List<PricingRule> Rules { get; } = new();
        public List<PricingCalculationLog> Logs { get; } = new();
        public decimal OccupancyRate { get; set; }

        public Task<IReadOnlyList<PricingRule>> GetActiveRulesForChargerAsync(Guid stationId, Guid chargerId, DateTimeOffset at, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<PricingRule>>(Rules);

        public Task<decimal> GetStationOccupancyRateAsync(Guid stationId, CancellationToken ct) => Task.FromResult(OccupancyRate);
        public Task AddCalculationLogAsync(PricingCalculationLog log, CancellationToken ct) { Logs.Add(log); return Task.CompletedTask; }
        public Task AttachCalculationLogToSessionAsync(Guid logId, Guid sessionId, CancellationToken ct)
        {
            var log = Logs.FirstOrDefault(x => x.Id == logId);
            if (log != null) log.SessionId = sessionId;
            return Task.CompletedTask;
        }
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<(IReadOnlyList<PricingRule> rules, long total)> SearchRulesAsync(PricingRuleType? ruleType, PricingScopeType? scopeType, Guid? stationId, Guid? chargerId, bool? isActive, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task<PricingRule?> FindRuleByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task AddRuleAsync(PricingRule rule, CancellationToken ct) => throw new NotImplementedException();
        public void RemoveRule(PricingRule rule) => throw new NotImplementedException();
        public Task<PricingTimeWindow?> FindTimeWindowByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<PricingTimeWindow>> GetTimeWindowsAsync(Guid ruleId, CancellationToken ct) => throw new NotImplementedException();
        public Task AddTimeWindowAsync(PricingTimeWindow item, CancellationToken ct) => throw new NotImplementedException();
        public void RemoveTimeWindow(PricingTimeWindow item) => throw new NotImplementedException();
        public Task<PricingOccupancyRule?> FindOccupancyRuleByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<PricingOccupancyRule>> GetOccupancyRulesAsync(Guid ruleId, CancellationToken ct) => throw new NotImplementedException();
        public Task AddOccupancyRuleAsync(PricingOccupancyRule item, CancellationToken ct) => throw new NotImplementedException();
        public void RemoveOccupancyRule(PricingOccupancyRule item) => throw new NotImplementedException();
        public Task<PricingHoliday?> FindHolidayByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<PricingHoliday>> GetHolidaysAsync(Guid ruleId, CancellationToken ct) => throw new NotImplementedException();
        public Task AddHolidayAsync(PricingHoliday item, CancellationToken ct) => throw new NotImplementedException();
        public void RemoveHoliday(PricingHoliday item) => throw new NotImplementedException();
        public Task<(IReadOnlyList<PricingCalculationLog> logs, long total)> SearchCalculationLogsAsync(Guid? stationId, Guid? chargerId, Guid? userId, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task<PricingCalculationLog?> FindCalculationLogByIdAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FakeChargerRepository : IChargerRepository
    {
        private readonly Charger _charger;
        public FakeChargerRepository(Charger charger) => _charger = charger;
        public Task<Charger?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult<Charger?>(_charger);
        public Task<(IReadOnlyList<Charger> chargers, long total)> GetByStationAsync(Guid stationId, ChargerStatus? status, int page, int pageSize, CancellationToken ct) => Task.FromResult(((IReadOnlyList<Charger>)new[] { _charger }, 1L));
        public Task<(IReadOnlyList<Charger> chargers, long total)> SearchAsync(string? search, Guid? stationId, ChargerStatus? status, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<ChargerStatusSummaryItem>> GetStatusSummaryAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<Charger?> FindByCodeAsync(string chargerCode, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> ExistsByCodeAsync(string chargerCode, CancellationToken ct) => throw new NotImplementedException();
        public Task AddAsync(Charger charger, CancellationToken ct) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<ChargerMonitoringSnapshot>> GetMonitoringSnapshotAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Charger>> GetAllAvailableWithStationAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Charger>> GetOfflineChargersAsync(TimeSpan timeoutThreshold, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Charger>> GetAllWithStationAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Charger>>(new List<Charger> { _charger });
    }

    private sealed class FakeCurrentUserService : ICurrentUserService
    {
        public FakeCurrentUserService(Guid userId) => UserId = userId;
        public Guid? UserId { get; }
        public bool IsAuthenticated => true;
    }

    private sealed class FakeStationRepository : IStationRepository
    {
        public Task<Station?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult<Station?>(new Station { Id = id, Name = "Station", Address = "Address" });
        public Task<bool> ExistsByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(true);
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<(IReadOnlyList<Station> stations, long total)> SearchAsync(string? search, StationStatus? status, bool onlyAvailable, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task AddAsync(Station station, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyList<Station>> FindAllWithCoordinatesAsync(CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FakeChargingSessionRepository : IChargingSessionRepository
    {
        public List<ChargingSession> Items { get; } = new();
        public Task AddAsync(ChargingSession session, CancellationToken ct) { Items.Add(session); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<ChargingSession?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(x => x.Id == id));
        public Task<(IReadOnlyList<ChargingSession> sessions, long total)> SearchAsync(Guid? userId, Guid? chargerId, SessionState? state, DateTime? from, DateTime? to, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task<(decimal totalEnergyKwh, decimal totalPaidAmount)> GetTotalsAsync(Guid? userId, Guid? chargerId, SessionState? state, DateTime? from, DateTime? to, CancellationToken ct) => throw new NotImplementedException();
        public Task<Dictionary<SessionState, int>> GetStateSummaryAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> HasOpenSessionByUserAsync(Guid userId, Guid? excludedSessionId, CancellationToken ct)
            => Task.FromResult(Items.Any(x =>
                x.UserId == userId
                && x.Id != excludedSessionId
                && (x.State == SessionState.CREATED
                    || x.State == SessionState.RUNNING
                    || x.State == SessionState.PAUSED
                    || x.State == SessionState.STOPPED)));
        public Task DeleteAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
    }

    private sealed class FakeInvoiceRepository : IInvoiceRepository
    {
        public Task<int> CountUnpaidByUserAsync(Guid userId, CancellationToken ct) => Task.FromResult(0);
        public Task<Invoice?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult<Invoice?>(null);
        public Task<Invoice?> FindBySessionIdAsync(Guid sessionId, CancellationToken ct) => Task.FromResult<Invoice?>(null);
        public Task<(IReadOnlyList<Invoice> invoices, long total)> SearchAsync(Guid? userId, InvoiceStatus? status, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task AddAsync(Invoice invoice, CancellationToken ct) => Task.CompletedTask;
        public Task DeleteAsync(Guid id, CancellationToken ct) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeWalletRepository : IWalletRepository
    {
        private readonly Wallet _wallet;
        public FakeWalletRepository(Guid userId, decimal balance) => _wallet = new Wallet { Id = Guid.NewGuid(), UserId = userId, Balance = balance };
        public Task<Wallet> GetOrCreateByUserIdAsync(Guid userId, CancellationToken ct) => Task.FromResult(_wallet);
        public Task<Wallet?> FindByUserIdAsync(Guid userId, CancellationToken ct) => Task.FromResult<Wallet?>(_wallet);
        public Task AddTransactionAsync(WalletTransaction transaction, CancellationToken ct) => Task.CompletedTask;
        public Task<WalletTransaction?> FindInvoicePaymentTransactionAsync(Guid userId, Guid invoiceId, CancellationToken ct) => Task.FromResult<WalletTransaction?>(null);
        public Task<(IReadOnlyList<WalletTransaction> items, long total)> GetTransactionsAsync(Guid walletId, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task<(IReadOnlyList<RichTransactionResponse> items, long total)> GetTransactionsRichAsync(Guid walletId, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task<WalletTransactionDetailResponse?> GetTransactionDetailAsync(Guid walletId, Guid txId, CancellationToken ct) => Task.FromResult<WalletTransactionDetailResponse?>(null);
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeBookingRepository : IBookingRepository
    {
        public Task<Booking?> GetActiveBookingForUserAndChargerAsync(Guid userId, Guid chargerId, CancellationToken ct) => Task.FromResult<Booking?>(null);
        public Task<Booking?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult<Booking?>(null);
        public Task<Booking?> GetActiveBookingForChargerAsync(Guid chargerId, CancellationToken ct) => Task.FromResult<Booking?>(null);
        public Task<Booking?> GetActiveBookingForUserAsync(Guid userId, CancellationToken ct) => Task.FromResult<Booking?>(null);
        public Task<Booking?> FindRelevantForSessionAsync(Guid userId, Guid chargerId, DateTime? sessionStartAt, DateTime? sessionEndAt, CancellationToken ct) => Task.FromResult<Booking?>(null);
        public Task<IReadOnlyList<Booking>> GetExpiredPendingBookingsAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<Booking?> GetRefundableBookingForChargerAsync(Guid chargerId, CancellationToken ct) => Task.FromResult<Booking?>(null);
        public Task AddAsync(Booking booking, CancellationToken ct) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        public Task<User?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult<User?>(null);
        public Task<string[]> GetUserRolesAsync(Guid userId, CancellationToken ct) => Task.FromResult(Array.Empty<string>());
        public Task<User?> FindByPhoneOrEmailAsync(string phoneOrEmail, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> PhoneExistsAsync(string phone, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> EmailExistsAsync(string email, CancellationToken ct) => throw new NotImplementedException();
        public Task AddUserAsync(User user, CancellationToken ct) => throw new NotImplementedException();
        public Task AddUserRoleAsync(UserRoleMap role, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> EmailExistsForOtherAsync(string email, Guid currentUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<bool> PhoneExistsForOtherAsync(string phone, Guid currentUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct) => throw new NotImplementedException();
        public Task<(IReadOnlyList<User> users, long total)> SearchUsersAsync(string? search, bool? isActive, bool? isVerified, int page, int pageSize, CancellationToken ct) => throw new NotImplementedException();
        public Task SetUserActiveAsync(Guid userId, bool isActive, CancellationToken ct) => throw new NotImplementedException();
        public Task ReplaceUserRolesAsync(Guid userId, string[] roles, CancellationToken ct) => throw new NotImplementedException();
        public Task<User?> FindByExternalLoginAsync(string provider, string providerUserId, CancellationToken ct) => Task.FromResult<User?>(null);
        public Task AddExternalLoginAsync(UserExternalLogin externalLogin, CancellationToken ct) => Task.CompletedTask;
        public Task<bool> HasExternalLoginAsync(Guid userId, string provider, CancellationToken ct) => Task.FromResult(false);
    }

    private sealed class FakePaymentTransactionRepository : IPaymentTransactionRepository
    {
        public Task<PaymentTransaction?> FindByIdAsync(Guid id, CancellationToken ct) => Task.FromResult<PaymentTransaction?>(null);
        public Task<PaymentTransaction?> FindByProviderTxIdAsync(string providerTxId, CancellationToken ct) => Task.FromResult<PaymentTransaction?>(null);
        public Task<PaymentTransaction?> FindByInvoiceIdAsync(Guid invoiceId, CancellationToken ct) => Task.FromResult<PaymentTransaction?>(null);
        public Task AddAsync(PaymentTransaction transaction, CancellationToken ct) => Task.CompletedTask;
        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeRealtimeNotifier : IRealtimeNotifier
    {
        public Task NotifyTelemetryAsync(Guid sessionId, string chargerCode, string sessionState, decimal energyKwh, decimal cost, decimal? lastWhTotal, decimal? voltage, decimal? current, decimal? powerW, CancellationToken ct) => Task.CompletedTask;
        public Task NotifySessionEndedAsync(Guid sessionId, string sessionState, string stopReason, decimal finalCost, decimal energyKwh, Guid invoiceId, decimal payableAmount, string currency, DateTime endedAt, CancellationToken ct) => Task.CompletedTask;
        public Task NotifyChargingStartBlockedAsync(Guid userId, int unpaidInvoiceCount, int unpaidInvoiceLimit, string message, CancellationToken ct) => Task.CompletedTask;
    }
}
