using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class PricingCalculationLogConfig : IEntityTypeConfiguration<PricingCalculationLog>
{
    public void Configure(EntityTypeBuilder<PricingCalculationLog> b)
    {
        b.ToTable("pricing_calculation_logs");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.StationId).HasColumnName("station_id").IsRequired();
        b.Property(x => x.ChargerId).HasColumnName("charger_id").IsRequired();
        b.Property(x => x.SessionId).HasColumnName("session_id");
        b.Property(x => x.BasePricePerKwh).HasColumnName("base_price_per_kwh").HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.TimeMultiplier).HasColumnName("time_multiplier").HasColumnType("numeric(8,4)").HasDefaultValue(1m);
        b.Property(x => x.OccupancyMultiplier).HasColumnName("occupancy_multiplier").HasColumnType("numeric(8,4)").HasDefaultValue(1m);
        b.Property(x => x.HolidayMultiplier).HasColumnName("holiday_multiplier").HasColumnType("numeric(8,4)").HasDefaultValue(1m);
        b.Property(x => x.FinalPricePerKwh).HasColumnName("final_price_per_kwh").HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.OccupancyRate).HasColumnName("occupancy_rate").HasColumnType("numeric(5,2)").IsRequired();
        b.Property(x => x.AppliedRulesJson).HasColumnName("applied_rules_json").HasColumnType("jsonb").HasDefaultValueSql("'[]'::jsonb");
        b.Property(x => x.CalculatedAt).HasColumnName("calculated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => x.UserId);
        b.HasIndex(x => x.StationId);
        b.HasIndex(x => x.ChargerId);
        b.HasIndex(x => x.SessionId);
        b.HasIndex(x => x.CalculatedAt);

        b.HasOne(x => x.Station).WithMany().HasForeignKey(x => x.StationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Charger).WithMany().HasForeignKey(x => x.ChargerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.SetNull);
    }
}
