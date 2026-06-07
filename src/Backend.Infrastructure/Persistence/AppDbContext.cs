using Microsoft.EntityFrameworkCore;
using Backend.Domain.Common;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence.Configurations;
using Microsoft.Net.Http.Headers;

namespace Backend.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserRoleMap> UserRoles => Set<UserRoleMap>();
    public DbSet<UserExternalLogin> UserExternalLogins => Set<UserExternalLogin>();
    public DbSet<OtpRequest> OtpRequests => Set<OtpRequest>();
    public DbSet<Station> Stations => Set<Station>();
    public DbSet<Charger> Chargers => Set<Charger>();
    public DbSet<ChargingSession> ChargingSessions => Set<ChargingSession>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<ChargerCommand> ChargerCommands => Set<ChargerCommand>();
    public DbSet<ChargingTelemetry> ChargingTelemetry => Set<ChargingTelemetry>();
    public DbSet<ChargerHeartbeat> ChargerHeartbeats => Set<ChargerHeartbeat>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<WalletTransaction> WalletTransactions => Set<WalletTransaction>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<VehicleModel> VehicleModels => Set<VehicleModel>();
    public DbSet<UserDevice> UserDevices => Set<UserDevice>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationReadStatus> NotificationReadStatuses => Set<NotificationReadStatus>();
    public DbSet<MembershipTier> MembershipTiers => Set<MembershipTier>();
    public DbSet<UserMembership> UserMemberships => Set<UserMembership>();
    public DbSet<PointTransaction> PointTransactions => Set<PointTransaction>();
    public DbSet<VoucherTemplate> VoucherTemplates => Set<VoucherTemplate>();
    public DbSet<UserVoucher> UserVouchers => Set<UserVoucher>();
    public DbSet<VoucherCampaign> VoucherCampaigns => Set<VoucherCampaign>();
    public DbSet<VoucherExchangeOption> VoucherExchangeOptions => Set<VoucherExchangeOption>();
    public DbSet<VoucherRedemption> VoucherRedemptions => Set<VoucherRedemption>();
    public DbSet<PricingRule> PricingRules => Set<PricingRule>();
    public DbSet<PricingTimeWindow> PricingTimeWindows => Set<PricingTimeWindow>();
    public DbSet<PricingOccupancyRule> PricingOccupancyRules => Set<PricingOccupancyRule>();
    public DbSet<PricingHoliday> PricingHolidays => Set<PricingHoliday>();
    public DbSet<PricingCalculationLog> PricingCalculationLogs => Set<PricingCalculationLog>();
    public DbSet<UserLocation> UserLocations => Set<UserLocation>();
    public DbSet<StationSuggestionLog> StationSuggestionLogs => Set<StationSuggestionLog>();
    public DbSet<UserNotificationPreference> UserNotificationPreferences => Set<UserNotificationPreference>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.HasPostgresEnum<UserRole>();
        modelBuilder.HasPostgresEnum<StationStatus>();
        modelBuilder.HasPostgresEnum<WalletTxType>();
        modelBuilder.HasPostgresEnum<PaymentStatus>();
        modelBuilder.HasPostgresEnum<PaymentType>();
        modelBuilder.ApplyConfiguration(new StationConfig());
        modelBuilder.ApplyConfiguration(new ChargerConfig());
        modelBuilder.ApplyConfiguration(new ChargingSessionConfig());
        modelBuilder.ApplyConfiguration(new InvoiceConfig());
        modelBuilder.ApplyConfiguration(new ChargerCommandConfig());
        modelBuilder.ApplyConfiguration(new ChargingTelemetryConfig());
        modelBuilder.ApplyConfiguration(new BookingConfig());
        modelBuilder.ApplyConfiguration(new VehicleModelConfig());
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override int SaveChanges()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var e in ChangeTracker.Entries<BaseEntity>())
        {
            if (e.State == EntityState.Added)
            {
                e.Entity.CreatedAt = now;
                e.Entity.UpdatedAt = now;
            }
            if (e.State == EntityState.Modified)
            {
                e.Entity.UpdatedAt = now;
            }
        }
        return base.SaveChanges();
    }
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var e in ChangeTracker.Entries<BaseEntity>())
        {
            if (e.State == EntityState.Added)
            {
                e.Entity.CreatedAt = now;
                e.Entity.UpdatedAt = now;
            }
            if (e.State == EntityState.Modified)
            {
                e.Entity.UpdatedAt = now;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
