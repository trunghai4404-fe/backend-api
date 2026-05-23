using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace Backend.Infrastructure.Persistence.Configurations;

public class ChargingSessionConfig : IEntityTypeConfiguration<ChargingSession>
{
    public void Configure(EntityTypeBuilder<ChargingSession> b)
    {
        b.ToTable("charging_sessions");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.ChargerId).HasColumnName("charger_id").IsRequired();

        b.Property(x => x.State)
            .HasColumnName("state")
            .HasConversion<string>()
            .HasMaxLength(50)
            .HasDefaultValue(SessionState.CREATED)
            .IsRequired();

        b.Property(x => x.StartAt).HasColumnName("start_at").HasColumnType("timestamptz");
        b.Property(x => x.EndAt).HasColumnName("end_at").HasColumnType("timestamptz");

        b.Property(x => x.EnergyKwh).HasColumnName("energy_kwh").HasColumnType("numeric(12,6)").HasDefaultValue(0m);
        b.Property(x => x.Cost).HasColumnName("cost").HasColumnType("numeric(12,2)").HasDefaultValue(0m);
        b.Property(x => x.LastEnergyWhTotal).HasColumnName("last_energy_wh_total").HasColumnType("numeric(18,3)");
        b.Property(x => x.TargetAmount).HasColumnName("target_amount").HasColumnType("numeric(12,2)");
        b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).HasDefaultValue("VND");
        b.Property(x => x.AppliedPricePerKwh).HasColumnName("applied_price_per_kwh").HasColumnType("numeric(12,2)");
        b.Property(x => x.PricingSnapshotJson).HasColumnName("pricing_snapshot_json").HasColumnType("jsonb");

        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => x.ChargerId);
        b.HasIndex(x => x.UserId);

        b.HasOne(x => x.Charger)
            .WithMany()
            .HasForeignKey(x => x.ChargerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Invoice)
            .WithOne(i => i.Session)
            .HasForeignKey<Invoice>(i => i.SessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
